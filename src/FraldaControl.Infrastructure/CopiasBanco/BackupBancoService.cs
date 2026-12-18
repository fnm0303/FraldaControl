using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.CopiasBanco;

public sealed class BackupBancoService : IBackupBancoService, IDisposable
{
    private const int Tentativas = 3;

    private const string MensagemBancoOcupado =
        "O banco de dados está ocupado no momento. Tente novamente em instantes.";

    private readonly string _connectionString;
    private readonly string _diretorioBackup;
    private readonly int _retencaoDias;
    private readonly TimeProvider _relogio;
    private readonly ILogger<BackupBancoService> _logger;
    private readonly SemaphoreSlim _semaforo = new(1, 1);

    public BackupBancoService(
        IConfiguration configuracao,
        IHostEnvironment ambiente,
        TimeProvider relogio,
        ILogger<BackupBancoService> logger)
    {
        _connectionString = configuracao.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' não configurada.");

        var diretorioConfigurado = configuracao["Backup:Diretorio"];
        if (string.IsNullOrWhiteSpace(diretorioConfigurado))
        {
            throw new InvalidOperationException(
                "Diretório de backup não configurado. Defina 'Backup:Diretorio' (em produção, use '/home/backups').");
        }

        _diretorioBackup = Path.IsPathRooted(diretorioConfigurado)
            ? Path.GetFullPath(diretorioConfigurado)
            : Path.GetFullPath(Path.Combine(ambiente.ContentRootPath, diretorioConfigurado));

        _retencaoDias = Math.Max(1, configuracao.GetValue<int?>("Backup:RetencaoDias") ?? 7);
        _relogio = relogio;
        _logger = logger;
    }

    public async Task<Result<BackupBancoDto>> GerarAsync(string prefixo, CancellationToken cancellationToken = default)
    {
        await _semaforo.WaitAsync(cancellationToken);

        try
        {
            Directory.CreateDirectory(_diretorioBackup);

            var agora = _relogio.GetUtcNow();
            var nomeArquivo = CriarNomeArquivo(prefixo, agora);
            var caminhoArquivo = Path.Combine(_diretorioBackup, nomeArquivo);

            for (var tentativa = 1; ; tentativa++)
            {
                try
                {
                    await ExecutarVacuumIntoAsync(caminhoArquivo, cancellationToken);
                    break;
                }
                catch (SqliteException excecao) when (EhBancoOcupado(excecao))
                {
                    ExcluirArquivoSeExistir(caminhoArquivo);

                    if (tentativa >= Tentativas)
                    {
                        return Result.Falha<BackupBancoDto>(CodigosErro.BancoOcupado, MensagemBancoOcupado);
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(100 * Math.Pow(2, tentativa - 1)), cancellationToken);
                }
                catch
                {
                    ExcluirArquivoSeExistir(caminhoArquivo);
                    throw;
                }
            }

            try
            {
                await LimparAntigosAsync(cancellationToken);
            }
            catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(excecao, "Não foi possível aplicar a retenção dos backups antigos.");
            }

            _logger.LogInformation("Backup do banco gerado em {CaminhoArquivo}.", caminhoArquivo);
            return Result.Ok(new BackupBancoDto(caminhoArquivo, nomeArquivo, agora));
        }
        finally
        {
            _semaforo.Release();
        }
    }

    public Task<int> LimparAntigosAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!Directory.Exists(_diretorioBackup))
        {
            return Task.FromResult(0);
        }

        var limite = _relogio.GetUtcNow().UtcDateTime.AddDays(-_retencaoDias);
        var arquivos = new DirectoryInfo(_diretorioBackup)
            .GetFiles("*.db", SearchOption.TopDirectoryOnly)
            .OrderByDescending(arquivo => arquivo.LastWriteTimeUtc)
            .ToList();

        var removidos = 0;

        // O primeiro item é sempre preservado, garantindo ao menos o backup mais recente.
        foreach (var arquivo in arquivos.Skip(1))
        {
            if (arquivo.LastWriteTimeUtc >= limite)
            {
                continue;
            }

            try
            {
                arquivo.Delete();
                removidos++;
            }
            catch (IOException excecao)
            {
                _logger.LogWarning(excecao, "Não foi possível remover o backup antigo {Arquivo}.", arquivo.FullName);
            }
            catch (UnauthorizedAccessException excecao)
            {
                _logger.LogWarning(excecao, "Não foi possível remover o backup antigo {Arquivo}.", arquivo.FullName);
            }
        }

        return Task.FromResult(removidos);
    }

    public void Dispose()
    {
        _semaforo.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task ExecutarVacuumIntoAsync(string caminhoArquivo, CancellationToken cancellationToken)
    {
        await using var conexao = new SqliteConnection(_connectionString);
        await conexao.OpenAsync(cancellationToken);

        await using (var comandoTimeout = conexao.CreateCommand())
        {
            comandoTimeout.CommandText = "PRAGMA busy_timeout = 5000;";
            await comandoTimeout.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var comando = conexao.CreateCommand();
        comando.CommandText = $"VACUUM INTO '{caminhoArquivo.Replace("'", "''")}';";
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    private string CriarNomeArquivo(string prefixo, DateTimeOffset agora)
    {
        var caracteres = prefixo
            .Trim()
            .ToLowerInvariant()
            .Select(caractere => char.IsLetterOrDigit(caractere) ? caractere : '-')
            .ToArray();

        var prefixoSanitizado = new string(caracteres).Trim('-');
        if (string.IsNullOrEmpty(prefixoSanitizado))
        {
            prefixoSanitizado = "backup";
        }

        var nomeBase = $"{prefixoSanitizado}-{agora.UtcDateTime:yyyyMMdd-HHmmss-fff}";
        var nome = $"{nomeBase}.db";
        var contador = 1;

        while (File.Exists(Path.Combine(_diretorioBackup, nome)))
        {
            nome = $"{nomeBase}-{contador}.db";
            contador++;
        }

        return nome;
    }

    private static bool EhBancoOcupado(SqliteException excecao)
    {
        return excecao.SqliteErrorCode is 5 or 6;
    }

    private static void ExcluirArquivoSeExistir(string caminhoArquivo)
    {
        try
        {
            if (File.Exists(caminhoArquivo))
            {
                File.Delete(caminhoArquivo);
            }
        }
        catch (IOException)
        {
            // A limpeza posterior de retenção remove o arquivo parcial quando possível.
        }
        catch (UnauthorizedAccessException)
        {
            // Idem.
        }
    }
}