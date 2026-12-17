using System.Globalization;
using System.Net;

using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;
using FraldaControl.IntegrationTests.Infraestrutura;
using FraldaControl.Web.Apresentacao;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Web;

public class MovimentacoesWebTests
{
    [Fact]
    public async Task AcessoAnonimoRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        foreach (var url in new[] { "/movimentacoes", "/movimentacoes/nova" })
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task UsuarioCriaMovimentacaoMasNaoAcessaEdicaoNemExclusao()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        var dataHoraInput = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1));
        var htmlNova = await ObterHtmlAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}&tipo=Entrada");
        Assert.Contains("Nova movimentação", htmlNova, StringComparison.Ordinal);
        Assert.Contains("Premium Care", htmlNova, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNova);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "2",
                ["DataHora"] = dataHoraInput,
                ["ValorReais"] = "59,90",
                ["Motivo"] = "Compra do mês"
            });

        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/movimentacoes", HttpTestes.Caminho(criacao));

        var htmlLista = await ObterHtmlAsync(cliente, "/movimentacoes");
        Assert.Contains("2 pacotes (60 un.)", htmlLista, StringComparison.Ordinal);
        Assert.Contains("R$ 59,90", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Compra do mês", htmlLista, StringComparison.Ordinal);
        Assert.Contains("Movimentação registrada com sucesso.", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/editar", htmlLista, StringComparison.Ordinal);
        Assert.DoesNotContain("/excluir", htmlLista, StringComparison.Ordinal);
        Assert.Equal(60, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        var movimentacaoId = (await ListarMovimentacoesAsync(fabrica)).Single().Id;

        using var edicao = await cliente.GetAsync($"/movimentacoes/{movimentacaoId}/editar");
        Assert.Equal(HttpStatusCode.Redirect, edicao.StatusCode);
        Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(edicao));

        token = await HttpTestes.ObterTokenAsync(cliente, "/");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{movimentacaoId}/excluir",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(exclusao));
    }

    [Fact]
    public async Task AdminCriaEditaEExcluiMovimentacaoComConversaoDeFusoEValor()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var localEsperado = ApresentacaoEstoque.ParaLocal(DateTimeOffset.UtcNow.AddHours(-2));
        var localSemSegundos = new DateTime(
            localEsperado.Year,
            localEsperado.Month,
            localEsperado.Day,
            localEsperado.Hour,
            localEsperado.Minute,
            0,
            DateTimeKind.Unspecified);
        var dataHoraUtcEsperada = ApresentacaoEstoque.ParaUtc(localSemSegundos);
        var dataHoraInput = ApresentacaoEstoque.FormatarDataHoraInput(dataHoraUtcEsperada);

        var htmlNova = await ObterHtmlAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}&tipo=Entrada");
        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNova);
        using var criacao = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "2",
                ["DataHora"] = dataHoraInput,
                ["ValorReais"] = "59.90",
                ["Motivo"] = "Compra do mês"
            });

        Assert.Equal(HttpStatusCode.Redirect, criacao.StatusCode);
        Assert.Equal("/movimentacoes", HttpTestes.Caminho(criacao));

        var movimentacao = (await ListarMovimentacoesAsync(fabrica)).Single();
        Assert.Equal(dataHoraUtcEsperada, movimentacao.DataHora);
        Assert.Equal(TimeSpan.Zero, movimentacao.DataHora.Offset);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(5990, movimentacao.ValorCentavos);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/movimentacoes/{movimentacao.Id}/editar");
        Assert.Contains("Editar movimentação", htmlEdicao, StringComparison.Ordinal);
        Assert.Contains("value=\"59,90\"", htmlEdicao, StringComparison.Ordinal);

        token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{movimentacao.Id}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = movimentacao.Id.ToString(),
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "3",
                ["DataHora"] = dataHoraInput,
                ["ValorReais"] = "80,00",
                ["Motivo"] = "Ajuste de compra"
            });

        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);
        var atualizada = await ObterMovimentacaoAsync(fabrica, movimentacao.Id);
        Assert.NotNull(atualizada);
        Assert.Equal(3, atualizada.Quantidade);
        Assert.Equal(90, atualizada.QuantidadeUnidades);
        Assert.Equal(8000, atualizada.ValorCentavos);
        Assert.Equal("Ajuste de compra", atualizada.Motivo);

        token = await HttpTestes.ObterTokenAsync(cliente, "/movimentacoes");
        using var exclusao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{movimentacao.Id}/excluir",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, exclusao.StatusCode);
        Assert.Null(await ObterMovimentacaoAsync(fabrica, movimentacao.Id));
        Assert.Equal(0, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        var htmlLista = await ObterHtmlAsync(cliente, "/movimentacoes");
        Assert.Contains("Movimentação excluída.", htmlLista, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaidaAcimaDoSaldoExibeMensagemExata()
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

        var htmlNova = await ObterHtmlAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}&tipo=Saida");
        var token = HttpTestes.ExtrairTokenAntiforgery(htmlNova);
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Saida",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "2",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1)),
                ["Motivo"] = "Uso"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains(
            "Estoque insuficiente: disponível 30, solicitado 60.",
            html,
            StringComparison.Ordinal);
        Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task EdicaoComSaldoInsuficienteMantemDadosOriginais()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            1,
            EmbalagemMovimentacao.Pacote);
        var saidaId = await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            20,
            EmbalagemMovimentacao.Unidade,
            motivo: "Consumo");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/movimentacoes/{saidaId}/editar");
        var token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{saidaId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = saidaId.ToString(),
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Saida",
                ["Embalagem"] = "Unidade",
                ["Quantidade"] = "35",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1)),
                ["Motivo"] = "Consumo maior"
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains(
            "Estoque insuficiente: disponível 30, solicitado 35.",
            html,
            StringComparison.Ordinal);

        var saida = await ObterMovimentacaoAsync(fabrica, saidaId);
        Assert.NotNull(saida);
        Assert.Equal(20, saida.Quantidade);
        Assert.Equal("Consumo", saida.Motivo);
        Assert.Equal(10, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task FiltrosEPaginacaoPreservamSelecao()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoA = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Produto A");
        var produtoB = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            descricao: "Produto B");
        var outroUsuarioId = await EstoqueHelper.CriarUsuarioAsync(
            fabrica,
            "outro@teste.local",
            "Outro Usuário");

        var dataLocal = DateOnly.FromDateTime(ApresentacaoEstoque.ParaLocal(DateTimeOffset.UtcNow.AddDays(-1)));
        var baseUtc = ApresentacaoEstoque.ParaUtc(dataLocal.ToDateTime(new TimeOnly(10, 0)));

        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, produtoA, TipoMovimentacao.Entrada, 10, EmbalagemMovimentacao.Unidade,
            dataHora: baseUtc, motivo: "Filtro A1");
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, produtoA, TipoMovimentacao.Saida, 2, EmbalagemMovimentacao.Unidade,
            dataHora: baseUtc.AddMinutes(10), motivo: "Filtro A2");
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, produtoB, TipoMovimentacao.Entrada, 5, EmbalagemMovimentacao.Unidade,
            dataHora: baseUtc.AddMinutes(20), motivo: "Filtro B1", usuarioId: outroUsuarioId);
        await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica, produtoA, TipoMovimentacao.Entrada, 3, EmbalagemMovimentacao.Unidade,
            dataHora: baseUtc.AddMinutes(30), motivo: "Filtro A3", usuarioId: outroUsuarioId);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var porProduto = await ObterHtmlAsync(cliente, $"/movimentacoes?produtoId={produtoA}");
        Assert.Contains("Filtro A1", porProduto, StringComparison.Ordinal);
        Assert.Contains("Filtro A2", porProduto, StringComparison.Ordinal);
        Assert.Contains("Filtro A3", porProduto, StringComparison.Ordinal);
        Assert.DoesNotContain("Filtro B1", porProduto, StringComparison.Ordinal);

        var porTipo = await ObterHtmlAsync(cliente, "/movimentacoes?tipo=Saida");
        Assert.Contains("Filtro A2", porTipo, StringComparison.Ordinal);
        Assert.DoesNotContain("Filtro A1", porTipo, StringComparison.Ordinal);
        Assert.DoesNotContain("Filtro B1", porTipo, StringComparison.Ordinal);

        var porUsuario = await ObterHtmlAsync(cliente, $"/movimentacoes?usuarioId={outroUsuarioId}");
        Assert.Contains("Filtro B1", porUsuario, StringComparison.Ordinal);
        Assert.Contains("Filtro A3", porUsuario, StringComparison.Ordinal);
        Assert.DoesNotContain("Filtro A1", porUsuario, StringComparison.Ordinal);
        Assert.DoesNotContain("Filtro A2", porUsuario, StringComparison.Ordinal);

        var dataTexto = dataLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var porPeriodo = await ObterHtmlAsync(cliente, $"/movimentacoes?inicio={dataTexto}&fim={dataTexto}");
        Assert.Contains("Filtro A1", porPeriodo, StringComparison.Ordinal);
        Assert.Contains("Filtro B1", porPeriodo, StringComparison.Ordinal);

        var diaSeguinte = dataLocal.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var semPeriodo = await ObterHtmlAsync(cliente, $"/movimentacoes?inicio={diaSeguinte}");
        Assert.Contains("Nenhuma movimentação encontrada", semPeriodo, StringComparison.Ordinal);

        await WebEstoqueHelper.CriarMovimentacoesAsync(
            fabrica, produtoB, 51, baseUtc.AddHours(1));

        var pagina1 = await ObterHtmlAsync(cliente, $"/movimentacoes?produtoId={produtoB}");
        Assert.Contains("Página 1 de 2", pagina1, StringComparison.Ordinal);
        Assert.Contains("Próxima", pagina1, StringComparison.Ordinal);

        var pagina2 = await ObterHtmlAsync(cliente, $"/movimentacoes?produtoId={produtoB}&pagina=2");
        Assert.Contains("Página 2 de 2", pagina2, StringComparison.Ordinal);
        Assert.Contains("Anterior", pagina2, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminEditaMovimentacaoDeProdutoInativoMantendoOProdutoAtual()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        var movimentacaoId = await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            1,
            EmbalagemMovimentacao.Pacote,
            motivo: "Compra original");

        using (var escopo = fabrica.Services.CreateScope())
        {
            var produtos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await produtos.DesativarAsync(produtoId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/movimentacoes/{movimentacaoId}/editar");
        var inicioOpcao = htmlEdicao.IndexOf($"<option value=\"{produtoId}\"", StringComparison.Ordinal);
        Assert.True(inicioOpcao >= 0, "Opção do produto atual não encontrada.");
        var fimOpcao = htmlEdicao.IndexOf("</option>", inicioOpcao, StringComparison.Ordinal);
        var opcao = htmlEdicao[inicioOpcao..fimOpcao];

        Assert.Contains("selected=\"selected\"", opcao, StringComparison.Ordinal);
        Assert.DoesNotContain("disabled", opcao, StringComparison.Ordinal);
        Assert.Contains("(inativo)", opcao, StringComparison.Ordinal);

        var token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var atualizacao = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{movimentacaoId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = movimentacaoId.ToString(),
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "1",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1)),
                ["Motivo"] = "Correção em produto inativo"
            });

        Assert.Equal(HttpStatusCode.Redirect, atualizacao.StatusCode);
        var movimentacao = await ObterMovimentacaoAsync(fabrica, movimentacaoId);
        Assert.NotNull(movimentacao);
        Assert.Equal("Correção em produto inativo", movimentacao.Motivo);
        Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task AdminNaoTrocaMovimentacaoParaProdutoInativo()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoOrigem = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Origem");
        var produtoDestino = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            descricao: "Destino");
        var movimentacaoId = await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoOrigem,
            TipoMovimentacao.Entrada,
            1,
            EmbalagemMovimentacao.Pacote);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var produtos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await produtos.DesativarAsync(produtoDestino)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var htmlEdicao = await ObterHtmlAsync(cliente, $"/movimentacoes/{movimentacaoId}/editar");
        var token = HttpTestes.ExtrairTokenAntiforgery(htmlEdicao);
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{movimentacaoId}/editar",
            token,
            new Dictionary<string, string>
            {
                ["Id"] = movimentacaoId.ToString(),
                ["ProdutoId"] = produtoDestino.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "1",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1))
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains(
            "O produto selecionado está inativo. Escolha um produto ativo.",
            html,
            StringComparison.Ordinal);

        var movimentacao = await ObterMovimentacaoAsync(fabrica, movimentacaoId);
        Assert.NotNull(movimentacao);
        Assert.Equal(produtoOrigem, movimentacao.ProdutoId);
        Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoOrigem));
        Assert.Equal(0, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoDestino));
    }

    [Fact]
    public async Task ExclusaoDeEntradaQueDeixaSaldoNegativoEBloqueada()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");
        var entradaId = await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            2,
            EmbalagemMovimentacao.Pacote);
        var saidaId = await WebEstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            1,
            EmbalagemMovimentacao.Pacote);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, "/movimentacoes");
        using var exclusaoEntrada = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{entradaId}/excluir",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, exclusaoEntrada.StatusCode);
        var htmlErro = await ObterHtmlAsync(cliente, "/movimentacoes");
        Assert.Contains(
            "Não é possível excluir esta entrada: o saldo ficaria negativo (saldo atual 30, entrada de 60 un.).",
            htmlErro,
            StringComparison.Ordinal);
        Assert.NotNull(await ObterMovimentacaoAsync(fabrica, entradaId));
        Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        token = await HttpTestes.ObterTokenAsync(cliente, "/movimentacoes");
        using var exclusaoSaida = await HttpTestes.PostFormularioAsync(
            cliente,
            $"/movimentacoes/{saidaId}/excluir",
            token,
            new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Redirect, exclusaoSaida.StatusCode);
        Assert.Null(await ObterMovimentacaoAsync(fabrica, saidaId));
        Assert.Equal(60, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
        var htmlSucesso = await ObterHtmlAsync(cliente, "/movimentacoes");
        Assert.Contains("Movimentação excluída.", htmlSucesso, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProdutoInativoNaoRecebeNovaMovimentacao()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using (var escopo = fabrica.Services.CreateScope())
        {
            var produtos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await produtos.DesativarAsync(produtoId)).Sucesso);
        }

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}");
        using var resposta = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "1",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1))
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await HttpTestes.LerHtmlAsync(resposta);
        Assert.Contains("Produto inativo não recebe novas movimentações.", html, StringComparison.Ordinal);
        Assert.Empty(await ListarMovimentacoesAsync(fabrica));
    }

    [Fact]
    public async Task DataFuturaQuantidadeZeroEValorInvalidoGeramErrosClaros()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        var token = await HttpTestes.ObterTokenAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}");
        using var dataFutura = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "1",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(2))
            });

        Assert.Equal(HttpStatusCode.OK, dataFutura.StatusCode);
        var htmlDataFutura = await HttpTestes.LerHtmlAsync(dataFutura);
        Assert.Contains("A data e hora da movimentação não pode ser futura.", htmlDataFutura, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}");
        using var valorInvalido = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "1",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1)),
                ["ValorReais"] = "abc"
            });

        Assert.Equal(HttpStatusCode.OK, valorInvalido.StatusCode);
        var htmlValorInvalido = await HttpTestes.LerHtmlAsync(valorInvalido);
        Assert.Contains("Informe um valor válido, como 59,90.", htmlValorInvalido, StringComparison.Ordinal);

        token = await HttpTestes.ObterTokenAsync(cliente, $"/movimentacoes/nova?produtoId={produtoId}");
        using var quantidadeZero = await HttpTestes.PostFormularioAsync(
            cliente,
            "/movimentacoes/nova",
            token,
            new Dictionary<string, string>
            {
                ["ProdutoId"] = produtoId.ToString(),
                ["Tipo"] = "Entrada",
                ["Embalagem"] = "Pacote",
                ["Quantidade"] = "0",
                ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1))
            });

        Assert.Equal(HttpStatusCode.OK, quantidadeZero.StatusCode);
        var htmlQuantidadeZero = await HttpTestes.LerHtmlAsync(quantidadeZero);
        Assert.Contains("A quantidade deve ser maior que zero.", htmlQuantidadeZero, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostSemAntiforgeryRetornaBadRequest()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Premium Care");

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        using var conteudo = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ProdutoId"] = produtoId.ToString(),
            ["Tipo"] = "Entrada",
            ["Embalagem"] = "Pacote",
            ["Quantidade"] = "1",
            ["DataHora"] = ApresentacaoEstoque.FormatarDataHoraInput(DateTimeOffset.UtcNow.AddHours(-1))
        });

        using var resposta = await cliente.PostAsync("/movimentacoes/nova", conteudo);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    private static async Task<IReadOnlyList<MovimentacaoDto>> ListarMovimentacoesAsync(FabricaAplicacao fabrica)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
        var pagina = await servico.ListarAsync(new FiltroMovimentacoes(Pagina: 1));
        return pagina.Itens;
    }

    private static async Task<MovimentacaoDto?> ObterMovimentacaoAsync(FabricaAplicacao fabrica, Guid id)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
        return await servico.ObterAsync(id);
    }

    private static async Task<string> ObterHtmlAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await HttpTestes.LerHtmlAsync(resposta);
    }
}