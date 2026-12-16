using System.Net;

using FraldaControl.Application.Servicos;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class TamanhosWebTests
{
    [Fact]
    public async Task AdminCriaEditaDesativaEReativaTamanho()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlNovo = await ObterHtmlAsync(cliente, "/tamanhos/novo");
        Assert.Contains("Novo tamanho", htmlNovo, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNovo);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/tamanhos/novo",
            token,
            new Dictionary<string, string> { ["Descricao"] = "Especial", ["Ordem"] = "99" });
        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/tamanhos", HttpTestes.Caminho(criacao));

        var htmlLista = await ObterHtmlAsync(cliente, "/tamanhos");
        Assert.Contains("Especial", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Tamanho cadastrado com sucesso.", htmlLista, StringComparison.Ordinal);

        var tamanhoId = await ObterIdTamanhoAsync(fabrica, "Especial");

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/tamanhos/{tamanhoId}/editar");
        Assert.Contains("value=\"Especial\"", htmlEdicao, StringComparison.Ordinal);
        token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/tamanhos/{tamanhoId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = tamanhoId.ToString(),
                ["Descricao"] = "Especial Plus",
                ["Ordem"] = "98"
            });
        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);

        htmlLista = await ObterHtmlAsync(cliente, "/tamanhos");
        Assert.Contains("Especial Plus", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Tamanho atualizado com sucesso.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos");
        using var desativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/tamanhos/{tamanhoId}/desativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, desativacao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/tamanhos");
        Assert.Contains("Inativo", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Tamanho desativado.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos");
        using var reativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/tamanhos/{tamanhoId}/reativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, reativacao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/tamanhos");
        Assert.Contains("Ativo", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Tamanho reativado.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/tamanhos/{tamanhoId}/excluir",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        htmlLista = await ObterHtmlAsync(cliente, "/tamanhos");
        Assert.Contains("Tamanho excluído.", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("Especial Plus", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminRecebeErroDeValidacaoParaTamanhoDuplicado()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos/novo");
        using var descricaoDuplicada = await HttpTestes.PostFormularioAsync(
            cliente,
            "/tamanhos/novo",
            token,
            new Dictionary<string, string> { ["Descricao"] = "m", ["Ordem"] = "99" });
        Assert.Equal(HttpStatusCode.OK, descricaoDuplicada.StatusCode);
        var htmlDescricao = await HttpTestes.LerHtmlAsync(descricaoDuplicada);
        Assert.Contains("Já existe um tamanho com a descrição", htmlDescricao, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos/novo");
        using var ordemDuplicada = await HttpTestes.PostFormularioAsync(
            cliente,
            "/tamanhos/novo",
            token,
            new Dictionary<string, string> { ["Descricao"] = "Especial", ["Ordem"] = "3" });
        Assert.Equal(HttpStatusCode.OK, ordemDuplicada.StatusCode);
        var htmlOrdem = await HttpTestes.LerHtmlAsync(ordemDuplicada);
        Assert.Contains("Já existe um tamanho com a ordem 3.", htmlOrdem, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var tamanhos = await escopo.ServiceProvider.GetRequiredService<ServicoTamanhos>().ListarAsync();
        Assert.Equal(5, tamanhos.Count);
    }

    [Fact]
    public async Task AdminRecebeErroDeValidacaoParaCamposObrigatorios()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/tamanhos/novo");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/tamanhos/novo",
            token,
            new Dictionary<string, string> { ["Descricao"] = "  ", ["Ordem"] = "0" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Informe a descrição do tamanho.", html, StringComparison.Ordinal);
        Assert.Contains("A ordem deve ser maior que zero.", html, StringComparison.Ordinal);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }

    private static async Task<Guid> ObterIdTamanhoAsync(FabricaAplicacao fabrica, string descricao)
    {
        using var escopo = fabrica.Services.CreateScope();
        var tamanhos = await escopo.ServiceProvider.GetRequiredService<ServicoTamanhos>().ListarAsync();
        return tamanhos.Single(tamanho => tamanho.Descricao == descricao).Id;
    }
}