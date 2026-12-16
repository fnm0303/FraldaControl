using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Estoque;

public class ConsultaEstoqueTests
{
    [Fact]
    public async Task DashboardCalculaCardsAlertasETotalIncluindoProdutosInativos()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var criticoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Crítico");
        var atencaoProximaId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            tamanho: "G",
            descricao: "Atenção próxima");
        var atencaoDistanteId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Pampers",
            tamanho: "G",
            descricao: "Atenção distante");
        await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            tamanho: "M",
            descricao: "OK");
        var inativoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Inativo");

        await CriarSaldoAsync(fabrica, criticoId, 20);
        await CriarSaldoAsync(fabrica, atencaoProximaId, 21);
        await CriarSaldoAsync(fabrica, atencaoDistanteId, 49);
        await CriarSaldoAsync(fabrica, await ObterProdutoPorDescricaoAsync(fabrica, "OK"), 50);
        await CriarSaldoAsync(fabrica, inativoId, 10);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await servicoProdutos.DesativarAsync(inativoId)).Sucesso);
        }

        using var escopoConsulta = fabrica.Services.CreateScope();
        var consulta = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
        var dashboard = await consulta.ObterDashboardAsync();

        Assert.Equal(150, dashboard.TotalUnidadesEmEstoque);
        Assert.Equal(4, dashboard.ProdutosAtivos);
        Assert.Equal(1, dashboard.ProdutosCriticos);
        Assert.Equal(2, dashboard.ProdutosAtencao);
        Assert.Equal(
            [criticoId, atencaoProximaId, atencaoDistanteId],
            dashboard.PrecisaRepor.Select(item => item.ProdutoId));

        var critico = dashboard.PrecisaRepor[0];
        Assert.Equal(SituacaoEstoque.Critico, critico.Situacao);
        Assert.Equal(20, critico.SaldoUnidades);
        Assert.Equal(20, critico.EstoqueMinimo);
        Assert.Equal(50, critico.EstoqueIdeal);
        Assert.Equal(1, dashboard.PrecisaRepor[1].SaldoUnidades - 20);
        Assert.Equal(SituacaoEstoque.Atencao, dashboard.PrecisaRepor[1].Situacao);
        Assert.Equal(SituacaoEstoque.Atencao, dashboard.PrecisaRepor[2].Situacao);
        Assert.DoesNotContain(dashboard.PrecisaRepor, item => item.ProdutoId == inativoId);
        Assert.Equal(5, dashboard.UltimasMovimentacoes.Count);
    }

    [Fact]
    public async Task DashboardLimitaUltimasMovimentacoesA10EOrdenaPorDataHoraDecrescente()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var baseDataHora = DateTimeOffset.UtcNow.AddDays(-2);

        for (var indice = 0; indice < 12; indice++)
        {
            await EstoqueHelper.CriarMovimentacaoAsync(
                fabrica,
                produtoId,
                TipoMovimentacao.Entrada,
                quantidade: 1,
                EmbalagemMovimentacao.Unidade,
                dataHora: baseDataHora.AddMinutes(indice));
        }

        using var escopo = fabrica.Services.CreateScope();
        var consulta = escopo.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
        var dashboard = await consulta.ObterDashboardAsync();

        Assert.Equal(10, dashboard.UltimasMovimentacoes.Count);
        var datas = dashboard.UltimasMovimentacoes.Select(item => item.DataHora).ToList();
        Assert.Equal(datas.OrderByDescending(data => data), datas);
        Assert.Equal(baseDataHora.AddMinutes(11), datas[0]);
        Assert.Equal(baseDataHora.AddMinutes(2), datas[^1]);
    }

    [Fact]
    public async Task ListarMovimentacoesFiltraPorProdutoTipoPeriodoEUsuario()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        var adminId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var outroUsuarioId = await EstoqueHelper.CriarUsuarioAsync(
            fabrica,
            "outro@teste.local",
            "Outro Usuário");
        usuarioAtual.UsuarioId = adminId;

        var produtoA = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Produto A");
        var produtoB = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Produto B");
        var dataBase = DateTimeOffset.UtcNow.AddHours(-4);

        var m1 = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoA,
            TipoMovimentacao.Entrada,
            quantidade: 10,
            EmbalagemMovimentacao.Unidade,
            dataHora: dataBase.AddMinutes(0));

        var m2 = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoA,
            TipoMovimentacao.Saida,
            quantidade: 2,
            EmbalagemMovimentacao.Unidade,
            dataHora: dataBase.AddMinutes(10));

        usuarioAtual.UsuarioId = outroUsuarioId;

        var m3 = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoB,
            TipoMovimentacao.Entrada,
            quantidade: 5,
            EmbalagemMovimentacao.Unidade,
            dataHora: dataBase.AddMinutes(20));

        var m4 = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoA,
            TipoMovimentacao.Entrada,
            quantidade: 3,
            EmbalagemMovimentacao.Unidade,
            dataHora: dataBase.AddMinutes(30));

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

        var porProduto = await servico.ListarAsync(new FiltroMovimentacoes(ProdutoId: produtoA));
        Assert.Equal([m4, m2, m1], porProduto.Itens.Select(item => item.Id));
        Assert.Equal(3, porProduto.TotalItens);

        var porTipo = await servico.ListarAsync(new FiltroMovimentacoes(Tipo: TipoMovimentacao.Saida));
        Assert.Equal([m2], porTipo.Itens.Select(item => item.Id));

        var porUsuario = await servico.ListarAsync(new FiltroMovimentacoes(UsuarioId: outroUsuarioId));
        Assert.Equal([m4, m3], porUsuario.Itens.Select(item => item.Id));

        var porPeriodo = await servico.ListarAsync(new FiltroMovimentacoes(
            InicioUtc: dataBase.AddMinutes(10),
            FimUtc: dataBase.AddMinutes(30)));
        Assert.Equal([m3, m2], porPeriodo.Itens.Select(item => item.Id));

        var usuarios = await servico.ListarUsuariosAsync();
        Assert.Equal(["Administrador", "Outro Usuário"], usuarios.Select(item => item.Nome));
    }

    [Fact]
    public async Task ListarMovimentacoesPaginaEmBlocosDe50ENormalizaPaginaInvalida()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var dataBase = DateTimeOffset.UtcNow.AddHours(-5);

        for (var indice = 0; indice < 52; indice++)
        {
            await EstoqueHelper.CriarMovimentacaoAsync(
                fabrica,
                produtoId,
                TipoMovimentacao.Entrada,
                quantidade: 1,
                EmbalagemMovimentacao.Unidade,
                dataHora: dataBase.AddMinutes(indice));
        }

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

        var pagina1 = await servico.ListarAsync();
        Assert.Equal(50, pagina1.Itens.Count);
        Assert.Equal(52, pagina1.TotalItens);
        Assert.Equal(2, pagina1.TotalPaginas);
        Assert.Equal(1, pagina1.Pagina);
        Assert.True(pagina1.TemProximaPagina);
        Assert.False(pagina1.TemPaginaAnterior);
        Assert.Equal(dataBase.AddMinutes(51), pagina1.Itens[0].DataHora);

        var pagina2 = await servico.ListarAsync(new FiltroMovimentacoes(Pagina: 2));
        Assert.Equal(2, pagina2.Itens.Count);
        Assert.Equal(2, pagina2.Pagina);
        Assert.False(pagina2.TemProximaPagina);
        Assert.True(pagina2.TemPaginaAnterior);
        Assert.Equal(dataBase.AddMinutes(1), pagina2.Itens[0].DataHora);
        Assert.Equal(dataBase.AddMinutes(0), pagina2.Itens[1].DataHora);

        var paginaInvalida = await servico.ListarAsync(new FiltroMovimentacoes(Pagina: 0));
        Assert.Equal(1, paginaInvalida.Pagina);
    }

    [Fact]
    public async Task ConsultaProdutosCalculaPacotesAvulsosSituacaoEFiltraPorSituacaoEDetalhes()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoOkId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Ok com avulsas");
        var produtoCriticoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            descricao: "Crítico");
        var produtoInativoId = await EstoqueHelper.CriarProdutoAsync(
            fabrica,
            marca: "Huggies",
            tamanho: "G",
            descricao: "Inativo");

        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoOkId,
            TipoMovimentacao.Entrada,
            quantidade: 2,
            dataHora: DateTimeOffset.UtcNow.AddHours(-3));
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoOkId,
            TipoMovimentacao.Entrada,
            quantidade: 12,
            EmbalagemMovimentacao.Unidade,
            dataHora: DateTimeOffset.UtcNow.AddHours(-2));
        await CriarSaldoAsync(fabrica, produtoCriticoId, 20);
        await CriarSaldoAsync(fabrica, produtoInativoId, 5);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await servicoProdutos.DesativarAsync(produtoInativoId)).Sucesso);
        }

        using var escopoConsulta = fabrica.Services.CreateScope();
        var consulta = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();

        var ok = await consulta.ObterProdutoAsync(produtoOkId);
        Assert.NotNull(ok);
        Assert.Equal(72, ok.SaldoUnidades);
        Assert.Equal(2, ok.PacotesFechados);
        Assert.Equal(12, ok.UnidadesAvulsas);
        Assert.Equal(SituacaoEstoque.Ok, ok.Situacao);
        Assert.True(ok.PossuiMovimentacoes);

        var inativo = await consulta.ObterProdutoAsync(produtoInativoId);
        Assert.NotNull(inativo);
        Assert.Equal(5, inativo.SaldoUnidades);
        Assert.Null(inativo.Situacao);
        Assert.True(inativo.PossuiMovimentacoes);

        var criticos = await consulta.ListarProdutosAsync(new FiltroProdutos(Situacao: SituacaoEstoque.Critico));
        Assert.Equal([produtoCriticoId], criticos.Select(item => item.Id));

        var emOrdem = await consulta.ListarProdutosAsync(new FiltroProdutos(Situacao: SituacaoEstoque.Ok));
        Assert.Equal([produtoOkId], emOrdem.Select(item => item.Id));

        var inativos = await consulta.ListarProdutosAsync(new FiltroProdutos(Ativo: false));
        Assert.Equal([produtoInativoId], inativos.Select(item => item.Id));

        var detalhes = await consulta.ObterDetalhesAsync(produtoOkId);
        Assert.NotNull(detalhes);
        Assert.Equal(2, detalhes.Historico.Count);
        Assert.Equal(12, detalhes.Historico[0].QuantidadeUnidades);
        Assert.Equal(60, detalhes.Historico[1].QuantidadeUnidades);

        Assert.Null(await consulta.ObterProdutoAsync(Guid.NewGuid()));
        Assert.Null(await consulta.ObterDetalhesAsync(Guid.NewGuid()));
    }

    private static async Task CriarSaldoAsync(FabricaAplicacao fabrica, Guid produtoId, int unidades)
    {
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: unidades,
            EmbalagemMovimentacao.Unidade);
    }

    private static async Task<Guid> ObterProdutoPorDescricaoAsync(FabricaAplicacao fabrica, string descricao)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
        var produtos = await servico.ListarAsync();
        return produtos.Single(produto => produto.Descricao == descricao).Id;
    }
}