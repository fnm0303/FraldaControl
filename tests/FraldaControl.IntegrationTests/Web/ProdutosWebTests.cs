using System.Net;

using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class ProdutosWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        using var resposta = await cliente.GetAsync("/produtos");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
    }

    [Fact]
    public async Task UsuarioListaEDetalhaMasNaoAcessaTelasDeEscrita()
    {
        using var fabrica = new FabricaAplicacao();
        Guid produtoId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
            produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care", 30);
        }

        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Premium Care", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Pampers", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("Novo produto", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/editar", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/desativar", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlLista, StringComparison.Ordinal);

        var htmlDetalhes = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}");
        Assert.Contains("Premium Care", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Pampers", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Unidades por pacote", htmlDetalhes, StringComparison.Ordinal);
        Assert.DoesNotContain("/editar", htmlDetalhes, StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlDetalhes, StringComparison.Ordinal);

        foreach (var url in new[] { "/produtos/novo", $"/produtos/{produtoId}/editar" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        var token = await HttpTestes.ObterTokenAsync(cliente, "/");
        using var postDesativar = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/desativar",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, postDesativar.StatusCode);
        Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(postDesativar));
    }

    [Fact]
    public async Task AdminCriaEditaDesativaReativaEDetalhaProduto()
    {
        using var fabrica = new FabricaAplicacao();
        Guid marcaId;
        Guid tamanhoM;
        Guid tamanhoG;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            tamanhoM = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
            tamanhoG = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "G");
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlNovo = await ObterHtmlAsync(cliente, "/produtos/novo");
        Assert.Contains("Novo produto", htmlNovo, StringComparison.Ordinal);
        Assert.Contains("Alterar as unidades por pacote não modifica o histórico", htmlNovo, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNovo);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/produtos/novo",
            token,
            new Dictionary<string, string>
            {
                ["MarcaId"] = marcaId.ToString(),
                ["TamanhoId"] = tamanhoM.ToString(),
                ["Descricao"] = "Premium Care",
                ["UnidadesPorPacote"] = "30"
            });
        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/produtos", HttpTestes.Caminho(criacao));

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Premium Care", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Pampers", htmlLista, StringComparison.Ordinal);
        Assert.Contains("30", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Produto cadastrado com sucesso.", htmlLista, StringComparison.Ordinal);

        var produtoId = await ObterIdProdutoAsync(fabrica, "Premium Care");

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}/editar");
        Assert.Contains("value=\"Premium Care\"", htmlEdicao, StringComparison.Ordinal);
        token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = produtoId.ToString(),
                ["MarcaId"] = marcaId.ToString(),
                ["TamanhoId"] = tamanhoG.ToString(),
                ["Descricao"] = "Premium Care Plus",
                ["UnidadesPorPacote"] = "32"
            });
        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);
        Assert.Equal("/produtos", HttpTestes.Caminho(atualizacao));

        htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Premium Care Plus", htmlLista, StringComparison.Ordinal);
        Assert.Contains("32", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Produto atualizado com sucesso.", htmlLista, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/produtos");
        using var desativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/desativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, desativacao.StatusCode);

        htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Inativo", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Produto desativado.", htmlLista, StringComparison.Ordinal);

        var htmlDetalhes = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}");
        Assert.Contains("Premium Care Plus", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Pampers", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("G", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("32", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Inativo", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("/editar", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("/reativar", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("/excluir", htmlDetalhes, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/produtos");
        using var reativacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/reativar",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, reativacao.StatusCode);

        var htmlReativado = await ObterHtmlAsync(cliente, $"/produtos?ativo=true");
        Assert.Contains("Premium Care Plus", htmlReativado, StringComparison.Ordinal);
        Assert.Contains("Ativo", htmlReativado, StringComparison.Ordinal);
        Assert.Contains("Produto reativado.", htmlReativado, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminExcluiProdutoSemDependencias()
    {
        using var fabrica = new FabricaAplicacao();
        Guid produtoId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
            produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care");
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/produtos");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/excluir",
            token,
            new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        Assert.Equal("/produtos", HttpTestes.Caminho(exclusao));

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Produto excluído.", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Nenhum produto cadastrado.", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminRecebeErroDeValidacaoParaProdutoDuplicado()
    {
        using var fabrica = new FabricaAplicacao();
        Guid marcaId;
        Guid tamanhoId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
            await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care", 30);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/produtos/novo");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/produtos/novo",
            token,
            new Dictionary<string, string>
            {
                ["MarcaId"] = marcaId.ToString(),
                ["TamanhoId"] = tamanhoId.ToString(),
                ["Descricao"] = "  premium care  ",
                ["UnidadesPorPacote"] = "30"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Já existe um produto com essa marca, tamanho e descrição.", html, StringComparison.Ordinal);
        Assert.Contains("value=\"  premium care  \"", html, StringComparison.Ordinal);

        using var escopoVerificacao = fabrica.Services.CreateScope();
        var produtos = await escopoVerificacao.ServiceProvider.GetRequiredService<ServicoProdutos>().ListarAsync();
        Assert.Single(produtos);
    }

    [Fact]
    public async Task AdminRecebeErroDeValidacaoParaCamposObrigatoriosEUnidadesInvalidas()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/produtos/novo");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/produtos/novo",
            token,
            new Dictionary<string, string>
            {
                ["MarcaId"] = string.Empty,
                ["TamanhoId"] = string.Empty,
                ["Descricao"] = "  ",
                ["UnidadesPorPacote"] = "0"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Selecione uma marca.", html, StringComparison.Ordinal);
        Assert.Contains("Selecione um tamanho.", html, StringComparison.Ordinal);
        Assert.Contains("Informe a descrição do produto.", html, StringComparison.Ordinal);
        Assert.Contains("As unidades por pacote devem estar entre 1 e 200.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminFiltraProdutosPorMarcaTamanhoEStatus()
    {
        using var fabrica = new FabricaAplicacao();
        Guid pampersId;
        Guid tamanhoM;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            pampersId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            var huggiesId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");
            tamanhoM = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
            var tamanhoG = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "G");

            await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoM, "Premium Care");
            var confortId = await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoG, "Confort");
            await CadastrosHelper.CriarProdutoAsync(servicos, huggiesId, tamanhoM, "Supreme");
            Assert.True((await servicos.GetRequiredService<ServicoProdutos>().DesativarAsync(confortId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var porMarca = await ObterHtmlAsync(cliente, $"/produtos?marcaId={pampersId}");
        Assert.Contains("Premium Care", porMarca, StringComparison.Ordinal);
        Assert.Contains("Confort", porMarca, StringComparison.Ordinal);
        Assert.DoesNotContain("Supreme", porMarca, StringComparison.Ordinal);

        var porTamanho = await ObterHtmlAsync(cliente, $"/produtos?tamanhoId={tamanhoM}");
        Assert.Contains("Premium Care", porTamanho, StringComparison.Ordinal);
        Assert.Contains("Supreme", porTamanho, StringComparison.Ordinal);
        Assert.DoesNotContain("Confort", porTamanho, StringComparison.Ordinal);

        var inativos = await ObterHtmlAsync(cliente, "/produtos?ativo=false");
        Assert.Contains("Confort", inativos, StringComparison.Ordinal);
        Assert.DoesNotContain("Premium Care", inativos, StringComparison.Ordinal);
        Assert.DoesNotContain("Supreme", inativos, StringComparison.Ordinal);

        var ativos = await ObterHtmlAsync(cliente, "/produtos?ativo=true");
        Assert.Contains("Premium Care", ativos, StringComparison.Ordinal);
        Assert.Contains("Supreme", ativos, StringComparison.Ordinal);
        Assert.DoesNotContain("Confort", ativos, StringComparison.Ordinal);

        var semResultado = await ObterHtmlAsync(cliente, $"/produtos?marcaId={pampersId}&tamanhoId={tamanhoM}&ativo=false");
        Assert.Contains("Nenhum produto encontrado para os filtros selecionados.", semResultado, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminRecebeErroAoSelecionarMarcaOuTamanhoInativo()
    {
        using var fabrica = new FabricaAplicacao();
        Guid marcaInativaId;
        Guid tamanhoInativoId;
        Guid marcaAtivaId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            marcaInativaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            marcaAtivaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");
            tamanhoInativoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
            Assert.True((await servicos.GetRequiredService<ServicoMarcas>().DesativarAsync(marcaInativaId)).Sucesso);
            Assert.True((await servicos.GetRequiredService<ServicoTamanhos>().DesativarAsync(tamanhoInativoId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlNovo = await ObterHtmlAsync(cliente, "/produtos/novo");
        Assert.Contains("(inativa)", htmlNovo, StringComparison.Ordinal);
        Assert.Contains("(inativo)", htmlNovo, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNovo);
        using var marcaInativa = await HttpTestes.PostFormularioAsync(
            cliente,
            "/produtos/novo",
            token,
            new Dictionary<string, string>
            {
                ["MarcaId"] = marcaInativaId.ToString(),
                ["TamanhoId"] = tamanhoInativoId.ToString(),
                ["Descricao"] = "Premium Care",
                ["UnidadesPorPacote"] = "30"
            });
        Assert.Equal(HttpStatusCode.OK, marcaInativa.StatusCode);
        var htmlMarcaInativa = await HttpTestes.LerHtmlAsync(marcaInativa);
        Assert.Contains("A marca selecionada está inativa. Escolha uma marca ativa.", htmlMarcaInativa, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, "/produtos/novo");
        using var tamanhoInativo = await HttpTestes.PostFormularioAsync(
            cliente,
            "/produtos/novo",
            token,
            new Dictionary<string, string>
            {
                ["MarcaId"] = marcaAtivaId.ToString(),
                ["TamanhoId"] = tamanhoInativoId.ToString(),
                ["Descricao"] = "Premium Care",
                ["UnidadesPorPacote"] = "30"
            });
        Assert.Equal(HttpStatusCode.OK, tamanhoInativo.StatusCode);
        var htmlTamanhoInativo = await HttpTestes.LerHtmlAsync(tamanhoInativo);
        Assert.Contains("O tamanho selecionado está inativo. Escolha um tamanho ativo.", htmlTamanhoInativo, StringComparison.Ordinal);

        using var escopoVerificacao = fabrica.Services.CreateScope();
        var produtos = await escopoVerificacao.ServiceProvider.GetRequiredService<ServicoProdutos>().ListarAsync();
        Assert.Empty(produtos);
    }

    [Fact]
    public async Task AdminEditaProdutoMantendoMarcaETamanhoInativos()
    {
        using var fabrica = new FabricaAplicacao();
        Guid marcaId;
        Guid tamanhoId;
        Guid produtoId;
        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
            tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
            produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care", 30);
            Assert.True((await servicos.GetRequiredService<ServicoMarcas>().DesativarAsync(marcaId)).Sucesso);
            Assert.True((await servicos.GetRequiredService<ServicoTamanhos>().DesativarAsync(tamanhoId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}/editar");
        Assert.Contains($"<option value=\"{marcaId}\" selected=\"selected\">", htmlEdicao, StringComparison.Ordinal);
        Assert.Contains($"<option value=\"{tamanhoId}\" selected=\"selected\">", htmlEdicao, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = produtoId.ToString(),
                ["MarcaId"] = marcaId.ToString(),
                ["TamanhoId"] = tamanhoId.ToString(),
                ["Descricao"] = "Premium Care Plus",
                ["UnidadesPorPacote"] = "32"
            });

        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);
        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Premium Care Plus", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Produto atualizado com sucesso.", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DetalhesDeProdutoInexistenteRedirecionaComErro()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        using var resposta = await cliente.GetAsync($"/produtos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/produtos", HttpTestes.Caminho(resposta));

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Produto não encontrado.", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminNaoVeExcluirParaProdutoComMovimentacoesEOfertaDesativacao()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            1,
            EmbalagemMovimentacao.Pacote);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("Possui movimentações", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlLista, StringComparison.Ordinal);

        var htmlDetalhes = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}");
        Assert.Contains(
            "Produto com movimentações ou configuração de estoque: não pode ser excluído",
            htmlDetalhes,
            StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlDetalhes, StringComparison.Ordinal);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/produtos");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/produtos/{produtoId}/excluir",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        Assert.Equal("/produtos", HttpTestes.Caminho(exclusao));

        htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains(
            "O produto possui movimentações ou configuração de estoque e não pode ser excluído.",
            htmlLista,
            StringComparison.Ordinal);
        Assert.Contains("Desative-o", htmlLista, StringComparison.Ordinal);

        using var escopo = fabrica.Services.CreateScope();
        var produto = await escopo.ServiceProvider
            .GetRequiredService<ServicoProdutos>()
            .ObterAsync(produtoId);
        Assert.NotNull(produto);
    }

    [Fact]
    public async Task ProdutoComMovimentacoesExibeSaldoPacotesSituacaoEHistorico()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            descricao: "Premium Care",
            unidadesPorPacote: 30);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            2,
            EmbalagemMovimentacao.Pacote);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            12,
            EmbalagemMovimentacao.Unidade,
            motivo: "Uso diário");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlLista = await ObterHtmlAsync(cliente, "/produtos");
        Assert.Contains("48 un.", htmlLista, StringComparison.Ordinal);
        Assert.Contains("1 pacote fechado + 18 unidades avulsas", htmlLista, StringComparison.Ordinal);
        Assert.Contains("20 / 50", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Atenção", htmlLista, StringComparison.Ordinal);

        var somenteAtencao = await ObterHtmlAsync(cliente, "/produtos?situacao=Atencao");
        Assert.Contains("Premium Care", somenteAtencao, StringComparison.Ordinal);

        var somenteCritico = await ObterHtmlAsync(cliente, "/produtos?situacao=Critico");
        Assert.Contains("Nenhum produto encontrado para os filtros selecionados.", somenteCritico, StringComparison.Ordinal);

        var htmlDetalhes = await ObterHtmlAsync(cliente, $"/produtos/{produtoId}");
        Assert.Contains("48", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("1 pacote fechado + 18 unidades avulsas", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Atenção", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Histórico de movimentações", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("2 pacotes (60 un.)", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("12 unidades", htmlDetalhes, StringComparison.Ordinal);
        Assert.Contains("Uso diário", htmlDetalhes, StringComparison.Ordinal);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }

    private static async Task<Guid> ObterIdProdutoAsync(FabricaAplicacao fabrica, string descricao)
    {
        using var escopo = fabrica.Services.CreateScope();
        IReadOnlyList<ProdutoDto> produtos = await escopo.ServiceProvider
            .GetRequiredService<ServicoProdutos>()
            .ListarAsync();

        return produtos.Single(produto => produto.Descricao == descricao).Id;
    }
}