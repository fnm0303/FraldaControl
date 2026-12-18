using FraldaControl.Application.Abstractions;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Producao;

public class BackupBancoTests
{
    [Fact]
    public async Task BackupManualGeraArquivoSqliteValidoComDados()
    {
        using var fabrica = new FabricaAplicacao();
        await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var escopo = fabrica.Services.CreateScope();
        var backup = escopo.ServiceProvider.GetRequiredService<IBackupBancoService>();
        var resultado = await backup.GerarAsync("manual");

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Valor);
        Assert.True(File.Exists(resultado.Valor.CaminhoArquivo));
        Assert.StartsWith("manual-", resultado.Valor.NomeArquivo, StringComparison.Ordinal);
        Assert.StartsWith(fabrica.DiretorioBackup, resultado.Valor.CaminhoArquivo, StringComparison.OrdinalIgnoreCase);

        await using var conexao = new SqliteConnection($"Data Source={resultado.Valor.CaminhoArquivo};Mode=ReadOnly");
        await conexao.OpenAsync();

        await using var comando = conexao.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM Produtos WHERE Descricao = 'Premium Care';";
        Assert.Equal(1L, await comando.ExecuteScalarAsync());
    }

    [Fact]
    public async Task RetencaoRemoveBackupsAntigosEPreservaOsRecentes()
    {
        using var fabrica = new FabricaAplicacao();
        Directory.CreateDirectory(fabrica.DiretorioBackup);

        var agora = TimeProvider.System.GetUtcNow().UtcDateTime;
        var antigo = Path.Combine(fabrica.DiretorioBackup, "antigo-20200101-000000-000.db");
        var recente = Path.Combine(fabrica.DiretorioBackup, "recente-20261217-000000-000.db");

        await File.WriteAllBytesAsync(antigo, []);
        await File.WriteAllBytesAsync(recente, []);
        File.SetLastWriteTimeUtc(antigo, agora.AddDays(-30));
        File.SetLastWriteTimeUtc(recente, agora.AddDays(-1));

        using var escopo = fabrica.Services.CreateScope();
        var backup = escopo.ServiceProvider.GetRequiredService<IBackupBancoService>();
        var resultado = await backup.GerarAsync("manual");

        Assert.True(resultado.Sucesso);
        Assert.False(File.Exists(antigo));
        Assert.True(File.Exists(recente));
        Assert.True(File.Exists(resultado.Valor!.CaminhoArquivo));
    }

    [Fact]
    public async Task RetencaoPreservaAoMenosUmBackupMesmoQuandoTodosEstaoAntigos()
    {
        using var fabrica = new FabricaAplicacao();
        Directory.CreateDirectory(fabrica.DiretorioBackup);

        var agora = TimeProvider.System.GetUtcNow().UtcDateTime;
        var maisAntigo = Path.Combine(fabrica.DiretorioBackup, "antigo-20200101-000000-000.db");
        var maisRecente = Path.Combine(fabrica.DiretorioBackup, "antigo-20200201-000000-000.db");

        await File.WriteAllBytesAsync(maisAntigo, []);
        await File.WriteAllBytesAsync(maisRecente, []);
        File.SetLastWriteTimeUtc(maisAntigo, agora.AddDays(-20));
        File.SetLastWriteTimeUtc(maisRecente, agora.AddDays(-10));

        using var escopo = fabrica.Services.CreateScope();
        var backup = escopo.ServiceProvider.GetRequiredService<IBackupBancoService>();
        var removidos = await backup.LimparAntigosAsync();

        Assert.Equal(1, removidos);
        Assert.False(File.Exists(maisAntigo));
        Assert.True(File.Exists(maisRecente));
    }

    [Fact]
    public async Task InicializacaoCriaBackupPreDeployQuandoBancoJaExiste()
    {
        var diretorio = Path.Combine(Path.GetTempPath(), "fraldacontrol-testes", Guid.NewGuid().ToString("N"));

        try
        {
            using (var primeira = new FabricaAplicacao(diretorioExistente: diretorio))
            {
                using var cliente = HttpTestes.CriarCliente(primeira);
                using var resposta = await cliente.GetAsync("/health");
                resposta.EnsureSuccessStatusCode();
            }

            Assert.True(File.Exists(Path.Combine(diretorio, "fraldacontrol.teste.db")));

            using (var segunda = new FabricaAplicacao(diretorioExistente: diretorio))
            {
                using var cliente = HttpTestes.CriarCliente(segunda);
                using var resposta = await cliente.GetAsync("/health");
                resposta.EnsureSuccessStatusCode();

                var arquivos = Directory.GetFiles(Path.Combine(diretorio, "backups"), "pre-deploy-*.db");
                Assert.NotEmpty(arquivos);

                await using var conexao = new SqliteConnection($"Data Source={arquivos[0]};Mode=ReadOnly");
                await conexao.OpenAsync();

                await using var comando = conexao.CreateCommand();
                comando.CommandText = "SELECT COUNT(*) FROM __EFMigrationsHistory;";
                Assert.True((long)(await comando.ExecuteScalarAsync() ?? 0L) > 0);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();

            try
            {
                if (Directory.Exists(diretorio))
                {
                    Directory.Delete(diretorio, recursive: true);
                }
            }
            catch (IOException)
            {
                // Diretório temporário será limpo pelo sistema operacional.
            }
            catch (UnauthorizedAccessException)
            {
                // Idem.
            }
        }
    }
}