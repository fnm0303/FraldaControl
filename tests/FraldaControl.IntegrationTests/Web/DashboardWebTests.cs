using System.Net;

using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class DashboardWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        using var resposta = await cliente.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
    }

    [Fact]
    public async Task DashboardExibeCardsPrecisaReporEUltimasMovimentacoes()
    {
        using var fabrica = new FabricaAplicacao();

        var criticoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            descricao: "Crítico");
        var atencaoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            tamanho: "G",
            descricao: "Atenção");
        var okId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Pampers",
            tamanho: "G",
            descricao: "Estoque OK");
        var inativoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            tamanho: "M",
            descricao: "Produto inativo");

        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, criticoId, TipoMovimentacao.Entrada, 20, EmbalagemMovimentacao.Unidade);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, atencaoId, TipoMovimentacao.Entrada, 21, EmbalagemMovimentacao.Unidade);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, okId, TipoMovimentacao.Entrada, 50, EmbalagemMovimentacao.Unidade);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, inativoId, TipoMovimentacao.Entrada, 10, EmbalagemMovimentacao.Unidade);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var produtos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await produtos.DesativarAsync(inativoId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var html = await ObterHtmlAsync(cliente, "/");

        Assert.Contains("Total em estoque", html, StringComparison.Ordinal);
        Assert.Contains("Produtos ativos", html, StringComparison.Ordinal);
        Assert.Contains("Nível crítico", html, StringComparison.Ordinal);
        Assert.Contains("Atenção", html, StringComparison.Ordinal);
        Assert.Contains("101", html, StringComparison.Ordinal);
        Assert.Contains("Precisa repor", html, StringComparison.Ordinal);
        Assert.Contains("Últimas movimentações", html, StringComparison.Ordinal);

        var inicioRepor = html.IndexOf("Precisa repor", StringComparison.Ordinal);
        var fimRepor = html.IndexOf("Últimas movimentações", StringComparison.Ordinal);
        Assert.True(inicioRepor >= 0 && fimRepor > inicioRepor, "Seções do dashboard não encontradas.");
        var secaoRepor = html[inicioRepor..fimRepor];

        Assert.Contains("Crítico", secaoRepor, StringComparison.Ordinal);
        Assert.Contains("Atenção", secaoRepor, StringComparison.Ordinal);
        Assert.DoesNotContain("Produto inativo", secaoRepor, StringComparison.Ordinal);
        Assert.DoesNotContain("Estoque OK", secaoRepor, StringComparison.Ordinal);

        var posicaoCritico = secaoRepor.IndexOf("Crítico", StringComparison.Ordinal);
        var posicaoAtencao = secaoRepor.IndexOf("Atenção", StringComparison.Ordinal);
        Assert.True(posicaoCritico < posicaoAtencao, "O produto crítico deve aparecer antes do produto em atenção.");

        Assert.Contains("Nova entrada", html, StringComparison.Ordinal);
        Assert.Contains("Nova saída", html, StringComparison.Ordinal);
        Assert.Contains($"/movimentacoes/nova?produtoId={criticoId}", html, StringComparison.Ordinal);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }
}