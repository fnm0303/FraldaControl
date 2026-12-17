using System.Net;

using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class ConfiguracoesWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        foreach (var url in new[] { "/configuracoes", $"/configuracoes/produtos/{Guid.NewGuid()}" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task UsuarioNaoAcessaConfiguracoesNemVeMenu()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        var htmlHome = await ObterHtmlAsync(cliente, "/");
        Assert.DoesNotContain("/configuracoes", htmlHome, StringComparison.Ordinal);
        Assert.DoesNotContain("/usuarios", htmlHome, StringComparison.Ordinal);
        Assert.Contains("/conta/alterar-senha", htmlHome, StringComparison.Ordinal);

        foreach (var url in new[]
                 {
                     "/configuracoes",
                     $"/configuracoes/produtos/{produtoId}"
                 })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        var token = await HttpTestes.ObterTokenAsync(cliente, "/");

        foreach (var (url, campos) in new (string Url, Dictionary<string, string> Campos)[]
                 {
                     ("/configuracoes", new Dictionary<string, string>
                     {
                         ["EstoqueMinimoPadrao"] = "5",
                         ["EstoqueIdealPadrao"] = "15"
                     }),
                     ($"/configuracoes/produtos/{produtoId}", new Dictionary<string, string>
                     {
                         ["EstoqueMinimo"] = "5",
                         ["EstoqueIdeal"] = "15"
                     }),
                     ($"/configuracoes/produtos/{produtoId}/remover", new Dictionary<string, string>())
                 })
        {
            using var resposta = await HttpTestes.PostFormularioAsync(cliente, url, token, campos);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var global = await servico.ObterGlobalAsync();
        var produto = await servico.ObterProdutoAsync(produtoId);

        Assert.Equal(20, global.EstoqueMinimoPadrao);
        Assert.Equal(50, global.EstoqueIdealPadrao);
        Assert.NotNull(produto);
        Assert.False(produto.PossuiConfiguracao);
    }

    [Fact]
    public async Task AdminAtualizaPadroesGlobaisPelaTela()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlInicial = await ObterHtmlAsync(cliente, "/configuracoes");
        Assert.Contains("Configurações", htmlInicial, StringComparison.Ordinal);
        Assert.Contains("Padrões globais", htmlInicial, StringComparison.Ordinal);
        Assert.Contains("Premium Care", htmlInicial, StringComparison.Ordinal);
        Assert.Contains("Padrão global", htmlInicial, StringComparison.Ordinal);
        Assert.Contains("value=\"20\"", htmlInicial, StringComparison.Ordinal);
        Assert.Contains("value=\"50\"", htmlInicial, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlInicial);
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/configuracoes",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimoPadrao"] = "10",
                ["EstoqueIdealPadrao"] = "30"
            });

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/configuracoes", HttpTestes.Caminho(resposta));

        var htmlAtualizado = await ObterHtmlAsync(cliente, "/configuracoes");
        Assert.Contains("Padrões globais atualizados com sucesso.", htmlAtualizado, StringComparison.Ordinal);
        Assert.Contains("value=\"10\"", htmlAtualizado, StringComparison.Ordinal);
        Assert.Contains("value=\"30\"", htmlAtualizado, StringComparison.Ordinal);
        Assert.Contains("10 / 30", htmlAtualizado, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var global = await servico.ObterGlobalAsync();
        var produto = await servico.ObterProdutoAsync(produtoId);

        Assert.Equal(10, global.EstoqueMinimoPadrao);
        Assert.Equal(30, global.EstoqueIdealPadrao);
        Assert.NotNull(produto);
        Assert.Equal(10, produto.EstoqueMinimoEfetivo);
        Assert.Equal(30, produto.EstoqueIdealEfetivo);
    }

    [Fact]
    public async Task AdminNaoSalvaPadroesGlobaisInvalidos()
    {
        using var fabrica = new FabricaAplicacao();

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/configuracoes");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/configuracoes",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimoPadrao"] = "30",
                ["EstoqueIdealPadrao"] = "10"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("deve ser maior ou igual", html, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var global = await servico.ObterGlobalAsync();

        Assert.Equal(20, global.EstoqueMinimoPadrao);
        Assert.Equal(50, global.EstoqueIdealPadrao);
    }

    [Fact]
    public async Task AdminDefineEditaERemoveConfiguracaoDeProduto()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlProduto = await ObterHtmlAsync(cliente, $"/configuracoes/produtos/{produtoId}");
        Assert.Contains("Configuração de estoque", htmlProduto, StringComparison.Ordinal);
        Assert.Contains("Premium Care", htmlProduto, StringComparison.Ordinal);
        Assert.Contains("Usando padrão global (20 / 50)", htmlProduto, StringComparison.Ordinal);
        Assert.Contains("value=\"20\"", htmlProduto, StringComparison.Ordinal);
        Assert.Contains("value=\"50\"", htmlProduto, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlProduto);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/configuracoes/produtos/{produtoId}",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimo"] = "5",
                ["EstoqueIdeal"] = "15"
            });

        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/configuracoes", HttpTestes.Caminho(criacao));

        var htmlLista = await ObterHtmlAsync(cliente, "/configuracoes");
        Assert.Contains("Configuração do produto salva com sucesso.", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Configuração própria", htmlLista, StringComparison.Ordinal);
        Assert.Contains("5 / 15", htmlLista, StringComparison.Ordinal);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/configuracoes/produtos/{produtoId}");
        Assert.Contains("Usando configuração própria", htmlEdicao, StringComparison.Ordinal);
        Assert.Contains("value=\"5\"", htmlEdicao, StringComparison.Ordinal);
        Assert.Contains("value=\"15\"", htmlEdicao, StringComparison.Ordinal);
        Assert.Contains("Remover configuração", htmlEdicao, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var edicao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/configuracoes/produtos/{produtoId}",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimo"] = "8",
                ["EstoqueIdeal"] = "20"
            });

        Assert.Equal(HttpStatusCode.Redirect, edicao.StatusCode);
        Assert.Equal("/configuracoes", HttpTestes.Caminho(edicao));

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            var produto = await servico.ObterProdutoAsync(produtoId);

            Assert.NotNull(produto);
            Assert.True(produto.PossuiConfiguracao);
            Assert.Equal(8, produto.EstoqueMinimoEfetivo);
            Assert.Equal(20, produto.EstoqueIdealEfetivo);
        }

        token = await HttpTestes.ObterTokenAsync(cliente, "/configuracoes");
        using var remocao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/configuracoes/produtos/{produtoId}/remover",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, remocao.StatusCode);
        Assert.Equal("/configuracoes", HttpTestes.Caminho(remocao));

        var htmlAposRemocao = await ObterHtmlAsync(cliente, "/configuracoes");
        Assert.Contains("Configuração removida. O produto voltou a usar os padrões globais.", htmlAposRemocao, StringComparison.Ordinal);
        Assert.Contains("Padrão global", htmlAposRemocao, StringComparison.Ordinal);
        Assert.Contains("20 / 50", htmlAposRemocao, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            var produto = await servico.ObterProdutoAsync(produtoId);

            Assert.NotNull(produto);
            Assert.False(produto.PossuiConfiguracao);
            Assert.Equal(20, produto.EstoqueMinimoEfetivo);
            Assert.Equal(50, produto.EstoqueIdealEfetivo);
        }
    }

    [Fact]
    public async Task AdminNaoSalvaConfiguracaoDeProdutoInvalida()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, $"/configuracoes/produtos/{produtoId}");
        using var idealMenor = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/configuracoes/produtos/{produtoId}",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimo"] = "30",
                ["EstoqueIdeal"] = "10"
            });

        Assert.Equal(HttpStatusCode.OK, idealMenor.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(idealMenor);
        Assert.Contains("deve ser maior ou igual", html, StringComparison.Ordinal);
        Assert.Contains("Premium Care", html, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(html);
        using var minimoNegativo = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/configuracoes/produtos/{produtoId}",
            token,
            new Dictionary<string, string>
            {
                ["EstoqueMinimo"] = "-1",
                ["EstoqueIdeal"] = "10"
            });

        Assert.Equal(HttpStatusCode.OK, minimoNegativo.StatusCode);
        var htmlNegativo = await HttpTestes.LerHtmlAsync(minimoNegativo);
        Assert.Contains("maior ou igual a zero", htmlNegativo, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var produto = await servico.ObterProdutoAsync(produtoId);

        Assert.NotNull(produto);
        Assert.False(produto.PossuiConfiguracao);
        Assert.Equal(20, produto.EstoqueMinimoEfetivo);
        Assert.Equal(50, produto.EstoqueIdealEfetivo);
    }

    [Fact]
    public async Task ConfiguracaoDeProdutoInexistenteRedirecionaComErro()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var inexistente = Guid.NewGuid();
        using var resposta = await cliente.GetAsync($"/configuracoes/produtos/{inexistente}");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/configuracoes", HttpTestes.Caminho(resposta));

        var html = await ObterHtmlAsync(cliente, "/configuracoes");
        Assert.Contains("Produto não encontrado.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProdutoComConfiguracaoNaoExibeExcluirNaListaNemNosDetalhes()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 5, 15)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Premium Care", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Possui movimentações ou configuração", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlLista, StringComparison.Ordinal);
        Assert.Contains("/desativar", htmlLista, StringComparison.Ordinal);

        var htmlDetalhes = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}");
        Assert.Contains(
            "Produto com movimentações ou configuração de estoque: não pode ser excluído",
            htmlDetalhes,
            StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("/desativar", htmlDetalhes, StringComparison.Ordinal);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.RemoverProdutoAsync(produtoId)).Sucesso);
        }

        htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains($"/produtos/{produtoId}/excluir", htmlLista, StringComparison.Ordinal);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }
}