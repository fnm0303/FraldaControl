using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Infraestrutura;

/// <summary>
/// Sobe a aplicação real em ambiente <c>Testing</c>, com banco SQLite em
/// arquivo temporário próprio e chaves de Data Protection temporárias. Cada
/// instância isola seus dados; o arquivo é apagado no descarte.
/// </summary>
public sealed class FabricaAplicacao : WebApplicationFactory<Program>
{
    public const string EmailAdmin = "admin@teste.local";

    public const string SenhaAdmin = "SenhaTeste123";

    private readonly string _diretorio;
    private readonly bool _removerDiretorio;
    private readonly Action<IServiceCollection>? _configurarServicos;

    public FabricaAplicacao(
        Action<IServiceCollection>? configurarServicos = null,
        string? diretorioExistente = null)
    {
        _configurarServicos = configurarServicos;
        _removerDiretorio = diretorioExistente is null;
        _diretorio = diretorioExistente
            ?? Path.Combine(Path.GetTempPath(), "fraldacontrol-testes", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_diretorio);

        CaminhoBanco = Path.Combine(_diretorio, "fraldacontrol.teste.db");
        ConnectionString = $"Data Source={CaminhoBanco}";
        DiretorioBackup = Path.Combine(_diretorio, "backups");
    }

    public string CaminhoBanco { get; }

    public string ConnectionString { get; }

    public string DiretorioBackup { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var chavesDataProtection = Path.Combine(_diretorio, "keys");
        var configuracao = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["DataProtection:KeysPath"] = chavesDataProtection,
            ["Backup:Diretorio"] = DiretorioBackup,
            ["Backup:DiarioAtivo"] = "false",
            ["Seed:AdminEmail"] = EmailAdmin,
            ["Seed:AdminPassword"] = SenhaAdmin
        };

        // UseSetting alimenta a configuração do host antes de o Program ler a
        // connection string; ConfigureAppConfiguration cobre o restante do pipeline.
        foreach (var (chave, valor) in configuracao)
        {
            builder.UseSetting(chave, valor);
        }

        builder.ConfigureAppConfiguration((_, construtor) => construtor.AddInMemoryCollection(configuracao));

        if (_configurarServicos is not null)
        {
            builder.ConfigureTestServices(_configurarServicos);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        SqliteConnection.ClearAllPools();

        if (_removerDiretorio)
        {
            try
            {
                if (Directory.Exists(_diretorio))
                {
                    Directory.Delete(_diretorio, recursive: true);
                }
            }
            catch (IOException)
            {
                // Arquivo ainda em uso pelo sistema operacional; o diretório temporário será limpo depois.
            }
            catch (UnauthorizedAccessException)
            {
                // Idem.
            }
        }
    }
}