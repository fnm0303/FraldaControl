using System.Net;

using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class MarcasWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        using var resposta = await cliente.GetAsync("/marcas");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
    }

    [Fact]
    public async Task UsuarioListaMasNaoAcessaTelasDeEscrita()
    {
        using var fabrica = new FabricaAplicacao();
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        using var listagemMarcas = await cliente.GetAsync("/marcas");
        Assert.Equal(HttpStatusCode.OK, listagemMarcas.StatusCode);
        var htmlMarcas = await HttpTestes.LerHtmlAsync(listagemMarcas);
        Assert.DoesNotContain("Nova marca", htmlMarcas, StringComparison.Ordinal);
        Assert.DoesNotContain("/editar", htmlMarcas, StringComparison.Ordinal);

        using var listagemTamanhos = await cliente.GetAsync("/tamanhos");
        Assert.Equal(HttpStatusCode.OK, listagemTamanhos.StatusCode);
        var htmlTamanhos = await HttpTestes.LerHtmlAsync(listagemTamanhos);
        Assert.DoesNotContain("Novo tamanho", htmlTamanhos, StringComparison.Ordinal);

        foreach (var url in new[] { "/marcas/novo", "/tamanhos/novo", $"/marcas/{Guid.NewGuid()}/editar" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        var token = await HttpTestes.ObterTokenAsync(cliente, "/");
        using var postDesativar = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{Guid.NewGuid()}/desativar",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, postDesativar.StatusCode);
        Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(postDesativar));
    }

    [Fact]
    public async Task AdminCriaEditaDesativaEReativaMarca()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        using var telaNovo = await cliente.GetAsync("/marcas/novo");
        Assert.Equal(HttpStatusCode.OK, telaNovo.StatusCode);
        var htmlNovo = await HttpTestes.LerHtmlAsync(telaNovo);
        Assert.Contains("Nova marca", htmlNovo, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNovo);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/marcas/novo",
            token,
            new Dictionary<string, string> { ["Nome"] = "Pampers" });
        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/marcas", HttpTestes.Caminho(criacao));

        var htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("Pampers", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Marca cadastrada com sucesso.", htmlLista, StringComparison.Ordinal);

        var marcaId = await ObterIdMarcaAsync(fabrica, "Pampers");

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/marcas/{marcaId}/editar");
        Assert.Contains("value=\"Pampers\"", htmlEdicao, StringComparison.Ordinal);
        token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{marcaId}/editar",
            token,
            new Dictionary<string, string> { ["Id"] = marcaId.ToString(), ["Nome"] = "Huggies" });
        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);

        htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("Huggies", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Marca atualizada com sucesso.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/marcas");
        using var desativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{marcaId}/desativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, desativacao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("Inativa", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Marca desativada.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/marcas");
        using var reativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{marcaId}/reativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, reativacao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("Ativa", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Marca reativada.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/marcas");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{marcaId}/excluir",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("Marca excluída.", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Nenhuma marca cadastrada.", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminRecebeErroDeValidacaoParaMarcaDuplicada()
    {
        using var fabrica = new FabricaAplicacao();
        using (var escopo = fabrica.Services.CreateScope())
        {
            Assert.True((await escopo.ServiceProvider.GetRequiredService<ServicoMarcas>()
                .CriarAsync("Pampers")).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/marcas/novo");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/marcas/novo",
            token,
            new Dictionary<string, string> { ["Nome"] = "  pampers  " });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Já existe uma marca com o nome", html, StringComparison.Ordinal);

        using var escopoVerificacao = fabrica.Services.CreateScope();
        var marcas = await escopoVerificacao.ServiceProvider.GetRequiredService<ServicoMarcas>().ListarAsync();
        Assert.Single(marcas);
    }

    [Fact]
    public async Task ExcluirMarcaComProdutosExibeMensagemDeErro()
    {
        using var fabrica = new FabricaAplicacao();
        Guid marcaId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
            await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/marcas");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/marcas/{marcaId}/excluir",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);

        var htmlLista = await ObterHtmlAsync(cliente, "/marcas");
        Assert.Contains("não pode ser excluída", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Pampers", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostSemAntiforgeryRetorna400()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        using var conteudo = new FormUrlEncodedContent(new Dictionary<string, string> { ["Nome"] = "SemToken" });
        using var resposta = await cliente.PostAsync("/marcas/novo", conteudo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }

    private static async Task<Guid> ObterIdMarcaAsync(FabricaAplicacao fabrica, string nome)
    {
        using var escopo = fabrica.Services.CreateScope();
        var marcas = await escopo.ServiceProvider.GetRequiredService<ServicoMarcas>().ListarAsync();
        return marcas.Single(marca => marca.Nome == nome).Id;
    }
}