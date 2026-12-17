using System.Net;

using FraldaControl.Application.Abstractions;
using FraldaControl.Domain.Comum;
using FraldaControl.Infrastructure.Identity;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class UsuariosWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        foreach (var url in new[] { "/usuarios", "/usuarios/novo", $"/usuarios/{Guid.NewGuid()}/redefinir-senha" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task UsuarioNaoAcessaGestaoDeUsuarios()
    {
        using var fabrica = new FabricaAplicacao();
        var alvoId = await EstoqueHelper.CriarUsuarioAsync(fabrica, "alvo@teste.local");
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        var htmlHome = await ObterHtmlAsync(cliente, "/");
        Assert.DoesNotContain("/usuarios", htmlHome, StringComparison.Ordinal);
        Assert.DoesNotContain("/configuracoes", htmlHome, StringComparison.Ordinal);

        foreach (var url in new[]
                 {
                     "/usuarios",
                     "/usuarios/novo",
                     $"/usuarios/{alvoId}/redefinir-senha"
                 })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        var token = await HttpTestes.ObterTokenAsync(cliente, "/");

        foreach (var (url, campos) in new (string Url, Dictionary<string, string> Campos)[]
                 {
                     ("/usuarios/novo", new Dictionary<string, string>
                     {
                         ["NomeCompleto"] = "Intruso",
                         ["Email"] = "intruso@teste.local",
                         ["Senha"] = "SenhaForte123",
                         ["Papel"] = Papeis.Admin
                     }),
                     ($"/usuarios/{alvoId}/redefinir-senha", new Dictionary<string, string>
                     {
                         ["NovaSenha"] = "NovaSenha456"
                     }),
                     ($"/usuarios/{alvoId}/desativar", new Dictionary<string, string>()),
                     ($"/usuarios/{alvoId}/reativar", new Dictionary<string, string>())
                 })
        {
            using var resposta = await HttpTestes.PostFormularioAsync(cliente, url, token, campos);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
        var usuarios = await servico.ListarAsync();
        var alvo = usuarios.Single(usuario => usuario.Id == alvoId);

        Assert.DoesNotContain(usuarios, usuario => usuario.Email == "intruso@teste.local");
        Assert.True(alvo.Ativo);
    }

    [Fact]
    public async Task AdminListaECriaUsuarioPelaTela()
    {
        using var fabrica = new FabricaAplicacao();

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlLista = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Usuários", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Administrador", htmlLista, StringComparison.Ordinal);
        Assert.Contains(FabricaAplicacao.EmailAdmin, htmlLista, StringComparison.Ordinal);
        Assert.Contains("Novo usuário", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Redefinir senha", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Desativar", htmlLista, StringComparison.Ordinal);

        var htmlNovo = await ObterHtmlAsync(cliente, "/usuarios/novo");
        Assert.Contains("Novo usuário", htmlNovo, StringComparison.Ordinal);
        Assert.Contains("Mínimo de 10 caracteres, com letras e números.", htmlNovo, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNovo);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/usuarios/novo",
            token,
            new Dictionary<string, string>
            {
                ["NomeCompleto"] = "Maria Silva",
                ["Email"] = "maria@teste.local",
                ["Senha"] = "SenhaForte123",
                ["Papel"] = Papeis.Usuario
            });

        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(criacao));

        htmlLista = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Usuário criado com sucesso.", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Maria Silva", htmlLista, StringComparison.Ordinal);
        Assert.Contains("maria@teste.local", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Usuário", htmlLista, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
            var maria = (await servico.ListarAsync()).Single(usuario => usuario.Email == "maria@teste.local");

            Assert.Equal("Maria Silva", maria.NomeCompleto);
            Assert.Equal(Papeis.Usuario, maria.Papel);
            Assert.True(maria.Ativo);
        }

        using var clienteMaria = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(clienteMaria, "maria@teste.local", "SenhaForte123");
    }

    [Fact]
    public async Task AdminRecebeErroAoCriarUsuarioDuplicadoOuInvalido()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "maria@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/usuarios/novo");
        using var duplicado = await HttpTestes.PostFormularioAsync(
            cliente,
            "/usuarios/novo",
            token,
            new Dictionary<string, string>
            {
                ["NomeCompleto"] = "Outra Maria",
                ["Email"] = "maria@teste.local",
                ["Senha"] = "SenhaForte123",
                ["Papel"] = Papeis.Usuario
            });

        Assert.Equal(HttpStatusCode.OK, duplicado.StatusCode);
        var htmlDuplicado = await HttpTestes.LerHtmlAsync(duplicado);
        Assert.Contains("maria@teste.local", htmlDuplicado, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlDuplicado);
        using var senhaFraca = await HttpTestes.PostFormularioAsync(
            cliente,
            "/usuarios/novo",
            token,
            new Dictionary<string, string>
            {
                ["NomeCompleto"] = "João",
                ["Email"] = "joao@teste.local",
                ["Senha"] = "123",
                ["Papel"] = Papeis.Usuario
            });

        Assert.Equal(HttpStatusCode.OK, senhaFraca.StatusCode);
        var htmlSenhaFraca = await HttpTestes.LerHtmlAsync(senhaFraca);
        Assert.Contains("A senha deve ter entre 10 e 100 caracteres.", htmlSenhaFraca, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlSenhaFraca);
        using var papelInvalido = await HttpTestes.PostFormularioAsync(
            cliente,
            "/usuarios/novo",
            token,
            new Dictionary<string, string>
            {
                ["NomeCompleto"] = "João",
                ["Email"] = "joao@teste.local",
                ["Senha"] = "SenhaForte123",
                ["Papel"] = "SuperAdmin"
            });

        Assert.Equal(HttpStatusCode.OK, papelInvalido.StatusCode);
        var htmlPapelInvalido = await HttpTestes.LerHtmlAsync(papelInvalido);
        Assert.Contains("Papel inválido", htmlPapelInvalido, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
        var usuarios = await servico.ListarAsync();

        Assert.Equal(2, usuarios.Count);
        Assert.DoesNotContain(usuarios, usuario => usuario.Email == "joao@teste.local");
    }

    [Fact]
    public async Task AdminDesativaEReativaUsuario()
    {
        using var fabrica = new FabricaAplicacao();
        var usuarioId = await EstoqueHelper.CriarUsuarioAsync(fabrica, "maria@teste.local");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/usuarios");
        using var desativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/usuarios/{usuarioId}/desativar",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, desativacao.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(desativacao));

        var htmlDesativado = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Usuário desativado.", htmlDesativado, StringComparison.Ordinal);
        Assert.Contains("Inativo", htmlDesativado, StringComparison.Ordinal);
        Assert.Contains("/reativar", htmlDesativado, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
            Assert.False((await servico.ListarAsync()).Single(usuario => usuario.Id == usuarioId).Ativo);
        }

        using (var clienteInativo = HttpTestes.CriarCliente(fabrica))
        {
            var tokenLogin = await HttpTestes.ObterTokenAsync(clienteInativo, "/conta/login");
            using var login = await HttpTestes.PostFormularioAsync(
                clienteInativo,
                "/conta/login",
                tokenLogin,
                new Dictionary<string, string>
                {
                    ["Email"] = "maria@teste.local",
                    ["Senha"] = HttpTestes.SenhaPadrao
                });

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            Assert.Contains("inativo", await HttpTestes.LerHtmlAsync(login), StringComparison.OrdinalIgnoreCase);
        }

        token = await HttpTestes.ObterTokenAsync(cliente, "/usuarios");
        using var reativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/usuarios/{usuarioId}/reativar",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, reativacao.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(reativacao));

        var htmlReativado = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Usuário reativado.", htmlReativado, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
            Assert.True((await servico.ListarAsync()).Single(usuario => usuario.Id == usuarioId).Ativo);
        }

        using var clienteReativado = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(clienteReativado, "maria@teste.local");
    }

    [Fact]
    public async Task AdminRedefineSenhaDoUsuarioPelaTela()
    {
        using var fabrica = new FabricaAplicacao();
        var usuarioId = await EstoqueHelper.CriarUsuarioAsync(fabrica, "maria@teste.local", "Maria Silva");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlFormulario = await ObterHtmlAsync(cliente, $"/usuarios/{usuarioId}/redefinir-senha");
        Assert.Contains("Redefinir senha", htmlFormulario, StringComparison.Ordinal);
        Assert.Contains("Maria Silva", htmlFormulario, StringComparison.Ordinal);
        Assert.Contains("maria@teste.local", htmlFormulario, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlFormulario);
        using var senhaFraca = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/usuarios/{usuarioId}/redefinir-senha",
            token,
            new Dictionary<string, string>
            {
                ["NovaSenha"] = "123"
            });

        Assert.Equal(HttpStatusCode.OK, senhaFraca.StatusCode);
        var htmlSenhaFraca = await HttpTestes.LerHtmlAsync(senhaFraca);
        Assert.Contains("A nova senha deve ter entre 10 e 100 caracteres.", htmlSenhaFraca, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlSenhaFraca);
        using var redefinicao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/usuarios/{usuarioId}/redefinir-senha",
            token,
            new Dictionary<string, string>
            {
                ["NovaSenha"] = "NovaSenha456"
            });

        Assert.Equal(HttpStatusCode.Redirect, redefinicao.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(redefinicao));

        var htmlLista = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Senha redefinida com sucesso.", htmlLista, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var usuario = await gerenciador.FindByIdAsync(usuarioId.ToString());

            Assert.NotNull(usuario);
            Assert.False(await gerenciador.CheckPasswordAsync(usuario, HttpTestes.SenhaPadrao));
            Assert.True(await gerenciador.CheckPasswordAsync(usuario, "NovaSenha456"));
        }

        using var clienteMaria = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(clienteMaria, "maria@teste.local", "NovaSenha456");
    }

    [Fact]
    public async Task RedefinirSenhaDeUsuarioInexistenteRedirecionaComErro()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var inexistente = Guid.NewGuid();
        using var resposta = await cliente.GetAsync($"/usuarios/{inexistente}/redefinir-senha");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(resposta));

        var html = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Usuário não encontrado.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminNaoPodeDesativarAPropriaContaPelaTela()
    {
        using var fabrica = new FabricaAplicacao();
        var adminId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/usuarios");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/usuarios/{adminId}/desativar",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/usuarios", HttpTestes.Caminho(resposta));

        var html = await ObterHtmlAsync(cliente, "/usuarios");
        Assert.Contains("Você não pode desativar sua própria conta.", html, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
        Assert.True((await servico.ListarAsync()).Single(usuario => usuario.Id == adminId).Ativo);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }
}