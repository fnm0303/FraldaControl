using System.Net;

using FraldaControl.Domain.Comum;
using FraldaControl.Infrastructure.Identity;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class ContaWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        foreach (var url in new[] { "/conta/alterar-senha", "/conta/acesso-negado" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task UsuarioAlteraPropriaSenhaPelaTela()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "maria@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "maria@teste.local");

        var htmlFormulario = await ObterHtmlAsync(cliente, "/conta/alterar-senha");
        Assert.Contains("Alterar senha", htmlFormulario, StringComparison.Ordinal);
        Assert.Contains("Senha atual", htmlFormulario, StringComparison.Ordinal);
        Assert.Contains("Nova senha", htmlFormulario, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlFormulario);
        using var alteracao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/alterar-senha",
            token,
            new Dictionary<string, string>
            {
                ["SenhaAtual"] = HttpTestes.SenhaPadrao,
                ["NovaSenha"] = "NovaSenha456",
                ["ConfirmarNovaSenha"] = "NovaSenha456"
            });

        Assert.Equal(HttpStatusCode.Redirect, alteracao.StatusCode);
        Assert.Equal("/", HttpTestes.Caminho(alteracao));

        var htmlHome = await ObterHtmlAsync(cliente, "/");
        Assert.Contains("Senha alterada com sucesso.", htmlHome, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var usuario = await gerenciador.FindByEmailAsync("maria@teste.local");

            Assert.NotNull(usuario);
            Assert.False(await gerenciador.CheckPasswordAsync(usuario, HttpTestes.SenhaPadrao));
            Assert.True(await gerenciador.CheckPasswordAsync(usuario, "NovaSenha456"));
        }

        using var clienteNovo = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(clienteNovo, "maria@teste.local", "NovaSenha456");
    }

    [Fact]
    public async Task SenhaAtualIncorretaExibeErroEPreservaSenha()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "maria@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "maria@teste.local");

        var token = await HttpTestes.ObterTokenAsync(cliente, "/conta/alterar-senha");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/alterar-senha",
            token,
            new Dictionary<string, string>
            {
                ["SenhaAtual"] = "SenhaErrada123",
                ["NovaSenha"] = "NovaSenha456",
                ["ConfirmarNovaSenha"] = "NovaSenha456"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("A senha atual está incorreta.", html, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var usuario = await gerenciador.FindByEmailAsync("maria@teste.local");

        Assert.NotNull(usuario);
        Assert.True(await gerenciador.CheckPasswordAsync(usuario, HttpTestes.SenhaPadrao));
        Assert.False(await gerenciador.CheckPasswordAsync(usuario, "NovaSenha456"));
    }

    [Fact]
    public async Task NovaSenhaOuConfirmacaoInvalidaExibeErroEPreservaSenha()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "maria@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "maria@teste.local");

        var token = await HttpTestes.ObterTokenAsync(cliente, "/conta/alterar-senha");
        using var confirmacaoDiferente = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/alterar-senha",
            token,
            new Dictionary<string, string>
            {
                ["SenhaAtual"] = HttpTestes.SenhaPadrao,
                ["NovaSenha"] = "NovaSenha456",
                ["ConfirmarNovaSenha"] = "OutraSenha456"
            });

        Assert.Equal(HttpStatusCode.OK, confirmacaoDiferente.StatusCode);
        var htmlConfirmacao = await HttpTestes.LerHtmlAsync(confirmacaoDiferente);
        Assert.Contains("A confirmação não confere com a nova senha.", htmlConfirmacao, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlConfirmacao);
        using var senhaFraca = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/alterar-senha",
            token,
            new Dictionary<string, string>
            {
                ["SenhaAtual"] = HttpTestes.SenhaPadrao,
                ["NovaSenha"] = "123",
                ["ConfirmarNovaSenha"] = "123"
            });

        Assert.Equal(HttpStatusCode.OK, senhaFraca.StatusCode);
        var htmlSenhaFraca = await HttpTestes.LerHtmlAsync(senhaFraca);
        Assert.Contains("A nova senha deve ter entre 10 e 100 caracteres.", htmlSenhaFraca, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlSenhaFraca);
        using var semNumero = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/alterar-senha",
            token,
            new Dictionary<string, string>
            {
                ["SenhaAtual"] = HttpTestes.SenhaPadrao,
                ["NovaSenha"] = "somenteletras",
                ["ConfirmarNovaSenha"] = "somenteletras"
            });

        Assert.Equal(HttpStatusCode.OK, semNumero.StatusCode);

        using var escopo = fabrica.Services.CreateScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var usuario = await gerenciador.FindByEmailAsync("maria@teste.local");

        Assert.NotNull(usuario);
        Assert.True(await gerenciador.CheckPasswordAsync(usuario, HttpTestes.SenhaPadrao));
    }

    [Fact]
    public async Task PaginaDeAcessoNegadoExibeOrientacao()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "maria@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "maria@teste.local");

        var html = await ObterHtmlAsync(cliente, "/conta/acesso-negado");
        Assert.Contains("Acesso negado", html, StringComparison.Ordinal);
        Assert.Contains("restrita a administradores", html, StringComparison.Ordinal);
        Assert.Contains("Voltar ao início", html, StringComparison.Ordinal);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }
}