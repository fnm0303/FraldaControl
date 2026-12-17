using System.Net;

using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Domain.Comum;
using FraldaControl.Infrastructure.Identity;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Usuarios;

public class UsuarioAdminTests
{
    [Fact]
    public async Task CriarUsuarioComPapelEListar()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<IUsuarioAdminService>();

        var criacaoUsuario = await servico.CriarAsync(
            "Maria Silva",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        var criacaoAdmin = await servico.CriarAsync(
            "Ana Admin",
            "ana@teste.local",
            "SenhaForte123",
            Papeis.Admin);

        Assert.True(criacaoUsuario.Sucesso, criacaoUsuario.Mensagem);
        Assert.NotEqual(Guid.Empty, criacaoUsuario.Valor);
        Assert.True(criacaoAdmin.Sucesso, criacaoAdmin.Mensagem);

        var usuarios = await servico.ListarAsync();

        Assert.Equal(3, usuarios.Count);
        Assert.Equal(
            ["Administrador", "Ana Admin", "Maria Silva"],
            usuarios.Select(usuario => usuario.NomeCompleto));

        var maria = usuarios.Single(usuario => usuario.Email == "maria@teste.local");
        Assert.Equal(Papeis.Usuario, maria.Papel);
        Assert.True(maria.Ativo);
        Assert.NotEqual(default, maria.CriadoEm);

        var ana = usuarios.Single(usuario => usuario.Email == "ana@teste.local");
        Assert.Equal(Papeis.Admin, ana.Papel);

        var gerenciador = servicos.GetRequiredService<UserManager<ApplicationUser>>();
        var usuarioMaria = await gerenciador.FindByEmailAsync("maria@teste.local");
        Assert.NotNull(usuarioMaria);
        Assert.True(await gerenciador.IsInRoleAsync(usuarioMaria, Papeis.Usuario));
    }

    [Fact]
    public async Task CriarComEmailDuplicadoRetornaEmailDuplicado()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var primeiro = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(primeiro.Sucesso, primeiro.Mensagem);

        var duplicado = await servico.CriarAsync(
            "Outra Maria",
            "MARIA@teste.local",
            "SenhaForte123",
            Papeis.Usuario);

        Assert.False(duplicado.Sucesso);
        Assert.Equal(CodigosErro.EmailDuplicado, duplicado.Codigo);
        Assert.Single((await servico.ListarAsync())
, usuario => usuario.Email.Equals("maria@teste.local", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("somenteletras")]
    public async Task CriarComSenhaFracaRetornaSenhaInvalida(string senha)
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var resultado = await servico.CriarAsync("Maria", "maria@teste.local", senha, Papeis.Usuario);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.SenhaInvalida, resultado.Codigo);
        Assert.NotEmpty(resultado.Mensagem);
        Assert.DoesNotContain(
            await servico.ListarAsync(),
            usuario => usuario.Email == "maria@teste.local");
    }

    [Fact]
    public async Task CriarComDadosInvalidosRetornaErro()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var papelInvalido = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            "SuperAdmin");
        var nomeVazio = await servico.CriarAsync("   ", "maria@teste.local", "SenhaForte123", Papeis.Usuario);
        var emailVazio = await servico.CriarAsync("Maria", " ", "SenhaForte123", Papeis.Usuario);
        var senhaVazia = await servico.CriarAsync("Maria", "maria@teste.local", string.Empty, Papeis.Usuario);
        var emailInvalido = await servico.CriarAsync(
            "Maria",
            "email-invalido",
            "SenhaForte123",
            Papeis.Usuario);

        Assert.Equal(CodigosErro.PapelInvalido, papelInvalido.Codigo);
        Assert.Equal(CodigosErro.DadosInvalidos, nomeVazio.Codigo);
        Assert.Equal(CodigosErro.DadosInvalidos, emailVazio.Codigo);
        Assert.Equal(CodigosErro.SenhaInvalida, senhaVazia.Codigo);
        Assert.Equal(CodigosErro.DadosInvalidos, emailInvalido.Codigo);
        Assert.DoesNotContain(
            await servico.ListarAsync(),
            usuario => usuario.Email == "maria@teste.local");
    }

    [Fact]
    public async Task UsuarioInativoNaoAutenticaEReativacaoPermiteLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<IUsuarioAdminService>();
        var signInManager = servicos.GetRequiredService<SignInManager<ApplicationUser>>();
        var gerenciador = servicos.GetRequiredService<UserManager<ApplicationUser>>();

        var criacao = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(criacao.Sucesso, criacao.Mensagem);

        var usuario = await gerenciador.FindByIdAsync(criacao.Valor.ToString());
        Assert.NotNull(usuario);

        var loginAntes = await signInManager.CheckPasswordSignInAsync(
            usuario,
            "SenhaForte123",
            lockoutOnFailure: false);
        Assert.True(loginAntes.Succeeded);

        var desativacao = await servico.DesativarAsync(criacao.Valor);
        Assert.True(desativacao.Sucesso, desativacao.Mensagem);

        var loginInativo = await signInManager.CheckPasswordSignInAsync(
            usuario,
            "SenhaForte123",
            lockoutOnFailure: false);
        Assert.False(loginInativo.Succeeded);
        Assert.True(loginInativo.IsNotAllowed);

        var reativacao = await servico.ReativarAsync(criacao.Valor);
        Assert.True(reativacao.Sucesso, reativacao.Mensagem);

        var loginReativado = await signInManager.CheckPasswordSignInAsync(
            usuario,
            "SenhaForte123",
            lockoutOnFailure: false);
        Assert.True(loginReativado.Succeeded);
    }

    [Fact]
    public async Task DesativarEAtivarAtualizamSecurityStamp()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<IUsuarioAdminService>();
        var gerenciador = servicos.GetRequiredService<UserManager<ApplicationUser>>();

        var criacao = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(criacao.Sucesso, criacao.Mensagem);

        var usuario = await gerenciador.FindByIdAsync(criacao.Valor.ToString());
        Assert.NotNull(usuario);
        var stampInicial = usuario.SecurityStamp;
        Assert.False(string.IsNullOrEmpty(stampInicial));

        Assert.True((await servico.DesativarAsync(criacao.Valor)).Sucesso);
        Assert.False(usuario.Ativo);
        var stampDesativado = usuario.SecurityStamp;
        Assert.NotEqual(stampInicial, stampDesativado);

        Assert.True((await servico.ReativarAsync(criacao.Valor)).Sucesso);
        Assert.True(usuario.Ativo);
        Assert.NotEqual(stampDesativado, usuario.SecurityStamp);
    }

    [Fact]
    public async Task AdminNaoPodeDesativarAPropriaConta()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        var adminId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        usuarioAtual.UsuarioId = adminId;

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var resultado = await servico.DesativarAsync(adminId);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.OperacaoNaoPermitida, resultado.Codigo);
        var admin = (await servico.ListarAsync()).Single(usuario => usuario.Id == adminId);
        Assert.True(admin.Ativo);
    }

    [Fact]
    public async Task NaoPermiteDesativarOUltimoAdminAtivo()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        var adminId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var usuarioComum = await servico.CriarAsync(
            "Usuário Comum",
            "comum@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(usuarioComum.Sucesso, usuarioComum.Mensagem);
        usuarioAtual.UsuarioId = usuarioComum.Valor;

        var bloquearUltimo = await servico.DesativarAsync(adminId);
        Assert.False(bloquearUltimo.Sucesso);
        Assert.Equal(CodigosErro.OperacaoNaoPermitida, bloquearUltimo.Codigo);
        Assert.True((await servico.ListarAsync()).Single(usuario => usuario.Id == adminId).Ativo);

        var segundoAdmin = await servico.CriarAsync(
            "Segundo Admin",
            "admin2@teste.local",
            "SenhaForte123",
            Papeis.Admin);
        Assert.True(segundoAdmin.Sucesso, segundoAdmin.Mensagem);

        var desativarPrimeiro = await servico.DesativarAsync(adminId);
        Assert.True(desativarPrimeiro.Sucesso, desativarPrimeiro.Mensagem);

        var bloquearSegundo = await servico.DesativarAsync(segundoAdmin.Valor);
        Assert.False(bloquearSegundo.Sucesso);
        Assert.Equal(CodigosErro.OperacaoNaoPermitida, bloquearSegundo.Codigo);
    }

    [Fact]
    public async Task DesativarEReativarSaoIdempotentes()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();

        var criacao = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(criacao.Sucesso, criacao.Mensagem);

        Assert.True((await servico.DesativarAsync(criacao.Valor)).Sucesso);
        Assert.True((await servico.DesativarAsync(criacao.Valor)).Sucesso);
        Assert.True((await servico.ReativarAsync(criacao.Valor)).Sucesso);
        Assert.True((await servico.ReativarAsync(criacao.Valor)).Sucesso);

        var usuario = (await servico.ListarAsync()).Single(item => item.Id == criacao.Valor);
        Assert.True(usuario.Ativo);
    }

    [Fact]
    public async Task RedefinirSenhaInvalidaSenhaAntigaEAtualizaSecurityStamp()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<IUsuarioAdminService>();
        var gerenciador = servicos.GetRequiredService<UserManager<ApplicationUser>>();

        var criacao = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(criacao.Sucesso, criacao.Mensagem);

        var usuario = await gerenciador.FindByIdAsync(criacao.Valor.ToString());
        Assert.NotNull(usuario);
        var stampInicial = usuario.SecurityStamp;

        var redefinicao = await servico.RedefinirSenhaAsync(criacao.Valor, "NovaSenha456");

        Assert.True(redefinicao.Sucesso, redefinicao.Mensagem);
        Assert.False(await gerenciador.CheckPasswordAsync(usuario, "SenhaForte123"));
        Assert.True(await gerenciador.CheckPasswordAsync(usuario, "NovaSenha456"));
        Assert.NotEqual(stampInicial, usuario.SecurityStamp);
    }

    [Fact]
    public async Task RedefinirSenhaComSenhaFracaRetornaSenhaInvalidaEPreservaAtual()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<IUsuarioAdminService>();
        var gerenciador = servicos.GetRequiredService<UserManager<ApplicationUser>>();

        var criacao = await servico.CriarAsync(
            "Maria",
            "maria@teste.local",
            "SenhaForte123",
            Papeis.Usuario);
        Assert.True(criacao.Sucesso, criacao.Mensagem);

        var redefinicao = await servico.RedefinirSenhaAsync(criacao.Valor, "123");

        Assert.False(redefinicao.Sucesso);
        Assert.Equal(CodigosErro.SenhaInvalida, redefinicao.Codigo);

        var usuario = await gerenciador.FindByIdAsync(criacao.Valor.ToString());
        Assert.NotNull(usuario);
        Assert.True(await gerenciador.CheckPasswordAsync(usuario, "SenhaForte123"));
    }

    [Fact]
    public async Task OperacoesComUsuarioInexistenteRetornamUsuarioNaoEncontrado()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
        var inexistente = Guid.NewGuid();

        var desativar = await servico.DesativarAsync(inexistente);
        var reativar = await servico.ReativarAsync(inexistente);
        var redefinir = await servico.RedefinirSenhaAsync(inexistente, "NovaSenha456");

        Assert.Equal(CodigosErro.UsuarioNaoEncontrado, desativar.Codigo);
        Assert.Equal(CodigosErro.UsuarioNaoEncontrado, reativar.Codigo);
        Assert.Equal(CodigosErro.UsuarioNaoEncontrado, redefinir.Codigo);
    }

    [Fact]
    public async Task UsuarioInativoNaoAutenticaPelaTelaDeLogin()
    {
        using var fabrica = new FabricaAplicacao();

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<IUsuarioAdminService>();
            var criacao = await servico.CriarAsync(
                "Maria",
                "maria@teste.local",
                "SenhaForte123",
                Papeis.Usuario);
            Assert.True(criacao.Sucesso, criacao.Mensagem);
            Assert.True((await servico.DesativarAsync(criacao.Valor)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        var token = await HttpTestes.ObterTokenAsync(cliente, "/conta/login");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/conta/login",
            token,
            new Dictionary<string, string>
            {
                ["Email"] = "maria@teste.local",
                ["Senha"] = "SenhaForte123"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Usuário inativo. Procure o administrador.", html, StringComparison.Ordinal);
    }
}