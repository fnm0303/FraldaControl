using System.Net;

using FraldaControl.Domain.Comum;
using FraldaControl.IntegrationTests.Infraestrutura;

namespace FraldaControl.IntegrationTests.Web;

public class BackupWebTests
{
    [Fact]
    public async Task AcessoAnonimoAoBackupRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        using var resposta = await cliente.PostAsync(
            "/configuracoes/backup",
            new FormUrlEncodedContent(new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
    }

    [Fact]
    public async Task UsuarioComumNaoBaixaBackup()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");
        var token = await HttpTestes.ObterTokenAsync(cliente, "/");

        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/configuracoes/backup",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));

        var manuais = Directory.Exists(fabrica.DiretorioBackup)
            ? Directory.GetFiles(fabrica.DiretorioBackup, "manual-*.db")
            : Array.Empty<string>();
        Assert.Empty(manuais);
    }

    [Fact]
    public async Task AdminVeBotaoEBaixaBackupSqliteValido()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        using var pagina = await cliente.GetAsync("/configuracoes");
        Assert.Equal(HttpStatusCode.OK, pagina.StatusCode);

        var html = await HttpTestes.LerHtmlAsync(pagina);
        Assert.Contains("Baixar backup", html, StringComparison.Ordinal);
        Assert.Contains("/configuracoes/backup", html, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(html);
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/configuracoes/backup",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/vnd.sqlite3", resposta.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(resposta.Headers.CacheControl);
        Assert.True(resposta.Headers.CacheControl.NoStore);
        Assert.Contains(
            "manual-",
            resposta.Content.Headers.ContentDisposition?.ToString() ?? string.Empty,
            StringComparison.Ordinal);

        var bytes = await resposta.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 100);
        Assert.Equal("SQLite format 3\0"u8.ToArray(), bytes[..16]);

        var manuais = Directory.GetFiles(fabrica.DiretorioBackup, "manual-*.db");
        Assert.Empty(manuais);
    }
}