using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Estoque;

public class MovimentacaoTests
{
    [Fact]
    public async Task CriarEntradaEmPacoteGeraSaldoSnapshotEAuditoria()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        var adminId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        usuarioAtual.UsuarioId = adminId;

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, unidadesPorPacote: 30);
        var dataHora = DateTimeOffset.UtcNow.AddHours(-2);

        var movimentacaoId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 2,
            EmbalagemMovimentacao.Pacote,
            dataHora,
            valorReais: 59.90m,
            motivo: "  Compra do mês  ");

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
        var movimentacao = await servico.ObterAsync(movimentacaoId);

        Assert.NotNull(movimentacao);
        Assert.Equal(produtoId, movimentacao.ProdutoId);
        Assert.Equal("Premium Care", movimentacao.ProdutoDescricao);
        Assert.Equal("Pampers", movimentacao.MarcaNome);
        Assert.Equal("M", movimentacao.TamanhoDescricao);
        Assert.Equal(TipoMovimentacao.Entrada, movimentacao.Tipo);
        Assert.Equal(EmbalagemMovimentacao.Pacote, movimentacao.Embalagem);
        Assert.Equal(2, movimentacao.Quantidade);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(5990, movimentacao.ValorCentavos);
        Assert.Equal("Compra do mês", movimentacao.Motivo);
        Assert.Equal(adminId, movimentacao.RegistradoPorUsuarioId);
        Assert.Equal("Administrador", movimentacao.RegistradoPorUsuarioNome);
        Assert.Equal(TimeSpan.Zero, movimentacao.DataHora.Offset);
        Assert.Equal(dataHora.ToUniversalTime(), movimentacao.DataHora);

        var produto = await EstoqueHelper.ObterProdutoEstoqueAsync(fabrica, produtoId);
        Assert.Equal(60, produto.SaldoUnidades);
        Assert.Equal(2, produto.PacotesFechados);
        Assert.Equal(0, produto.UnidadesAvulsas);
        Assert.Equal(20, produto.EstoqueMinimo);
        Assert.Equal(50, produto.EstoqueIdeal);
        Assert.Equal(SituacaoEstoque.Ok, produto.Situacao);
        Assert.True(produto.PossuiMovimentacoes);

        using var escopoBanco = fabrica.Services.CreateScope();
        var banco = escopoBanco.ServiceProvider.GetRequiredService<Infrastructure.Persistence.FraldaControlDbContext>();
        var entidade = banco.MovimentacoesEstoque.Single(item => item.Id == movimentacaoId);
        Assert.NotEqual(default, entidade.CriadoEm);
        Assert.Equal(TimeSpan.Zero, entidade.CriadoEm.Offset);
        Assert.Equal(entidade.CriadoEm, entidade.AtualizadoEm);
    }

    [Fact]
    public async Task CriarSaidaAcimaDoSaldoRetornaEstoqueInsuficienteComMensagemClara()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        var resultado = await EstoqueHelper.TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            quantidade: 2);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.EstoqueInsuficiente, resultado.Codigo);
        Assert.Equal("Estoque insuficiente: disponível 30, solicitado 60.", resultado.Mensagem);
        Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task ProdutoInativoNaoRecebeNovaMovimentacaoMasAdminPodeCorrigirEExcluir()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var movimentacaoId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 2);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            Assert.True((await servicoProdutos.DesativarAsync(produtoId)).Sucesso);
        }

        var nova = await EstoqueHelper.TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            quantidade: 1,
            EmbalagemMovimentacao.Unidade);

        Assert.False(nova.Sucesso);
        Assert.Equal(CodigosErro.ProdutoInativo, nova.Codigo);
        Assert.Equal(60, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
            var atualizacao = await servico.AtualizarAsync(
                movimentacaoId,
                new DadosMovimentacao(
                    produtoId,
                    TipoMovimentacao.Entrada,
                    EmbalagemMovimentacao.Pacote,
                    2,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    ValorReais: 80m,
                    Motivo: "Correção de valor"));

            Assert.True(atualizacao.Sucesso, atualizacao.Mensagem);
        }

        var movimentacao = await ObterMovimentacaoAsync(fabrica, movimentacaoId);
        Assert.NotNull(movimentacao);
        Assert.Equal("Correção de valor", movimentacao.Motivo);
        Assert.Equal(8000, movimentacao.ValorCentavos);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
            var exclusao = await servico.ExcluirAsync(movimentacaoId);
            Assert.True(exclusao.Sucesso, exclusao.Mensagem);
        }

        Assert.Null(await ObterMovimentacaoAsync(fabrica, movimentacaoId));
        Assert.Equal(0, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task EditarMovimentacaoRevalidaSaldoERollbackEmFalha()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var entradaId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        var saidaId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            quantidade: 20,
            EmbalagemMovimentacao.Unidade);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
            var resultado = await servico.AtualizarAsync(
                saidaId,
                new DadosMovimentacao(
                    produtoId,
                    TipoMovimentacao.Saida,
                    EmbalagemMovimentacao.Unidade,
                    35,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    null,
                    "Consumo maior"));

            Assert.False(resultado.Sucesso);
            Assert.Equal(CodigosErro.EstoqueInsuficiente, resultado.Codigo);
            Assert.Equal("Estoque insuficiente: disponível 30, solicitado 35.", resultado.Mensagem);
        }

        var saida = await ObterMovimentacaoAsync(fabrica, saidaId);
        Assert.NotNull(saida);
        Assert.Equal(20, saida.Quantidade);
        Assert.Equal(20, saida.QuantidadeUnidades);
        Assert.Null(saida.Motivo);
        Assert.Equal(10, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        var entrada = await ObterMovimentacaoAsync(fabrica, entradaId);
        Assert.NotNull(entrada);
        Assert.Equal(30, entrada.QuantidadeUnidades);
    }

    [Fact]
    public async Task EditarMovimentacaoPodeTrocarProdutoValidandoOrigemEDestino()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoOrigem = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Origem");
        var produtoDestino = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Destino");

        var entradaOrigem = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoOrigem,
            TipoMovimentacao.Entrada,
            quantidade: 2);
        var saidaOrigem = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoOrigem,
            TipoMovimentacao.Saida,
            quantidade: 50,
            EmbalagemMovimentacao.Unidade);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoDestino,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

            var destinoInsuficiente = await servico.AtualizarAsync(
                saidaOrigem,
                new DadosMovimentacao(
                    produtoDestino,
                    TipoMovimentacao.Saida,
                    EmbalagemMovimentacao.Unidade,
                    50,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    null,
                    null));

            Assert.False(destinoInsuficiente.Sucesso);
            Assert.Equal(CodigosErro.EstoqueInsuficiente, destinoInsuficiente.Codigo);
            Assert.Equal("Estoque insuficiente: disponível 30, solicitado 50.", destinoInsuficiente.Mensagem);

            var retirarEntradaDeixariaOrigemNegativa = await servico.AtualizarAsync(
                entradaOrigem,
                new DadosMovimentacao(
                    produtoDestino,
                    TipoMovimentacao.Entrada,
                    EmbalagemMovimentacao.Pacote,
                    2,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    null,
                    null));

            Assert.False(retirarEntradaDeixariaOrigemNegativa.Sucesso);
            Assert.Equal(CodigosErro.EstoqueInsuficiente, retirarEntradaDeixariaOrigemNegativa.Codigo);

            Assert.Equal(10, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoOrigem));
            Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoDestino));

            var trocaValida = await servico.AtualizarAsync(
                saidaOrigem,
                new DadosMovimentacao(
                    produtoDestino,
                    TipoMovimentacao.Saida,
                    EmbalagemMovimentacao.Unidade,
                    20,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    null,
                    "Transferência corrigida"));

            Assert.True(trocaValida.Sucesso, trocaValida.Mensagem);
        }

        var saida = await ObterMovimentacaoAsync(fabrica, saidaOrigem);
        Assert.NotNull(saida);
        Assert.Equal(produtoDestino, saida.ProdutoId);
        Assert.Equal("Transferência corrigida", saida.Motivo);
        Assert.Equal(60, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoOrigem));
        Assert.Equal(10, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoDestino));
    }

    [Fact]
    public async Task ExcluirMovimentacaoRespeitaSaldoNegativo()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var entradaId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 2);
        var saidaId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Saida,
            quantidade: 1);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

            var exclusaoEntrada = await servico.ExcluirAsync(entradaId);
            Assert.False(exclusaoEntrada.Sucesso);
            Assert.Equal(CodigosErro.EstoqueInsuficiente, exclusaoEntrada.Codigo);
            Assert.Equal(30, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

            var exclusaoSaida = await servico.ExcluirAsync(saidaId);
            Assert.True(exclusaoSaida.Sucesso, exclusaoSaida.Mensagem);
            Assert.Equal(60, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

            var exclusaoEntradaDepois = await servico.ExcluirAsync(entradaId);
            Assert.True(exclusaoEntradaDepois.Sucesso, exclusaoEntradaDepois.Mensagem);
            Assert.Equal(0, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
        }
    }

    [Fact]
    public async Task AlterarUnidadesPorPacoteNaoRecalculaHistoricoEPreservaSnapshotNaEdicao()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica, unidadesPorPacote: 30);
        var movimentacaoId = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 2);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            var produtoEdicao = await servicoProdutos.ObterAsync(produtoId);
            Assert.NotNull(produtoEdicao);

            var atualizacaoProduto = await servicoProdutos.AtualizarAsync(
                produtoId,
                produtoEdicao.MarcaId,
                produtoEdicao.TamanhoId,
                produtoEdicao.Descricao,
                unidadesPorPacote: 40);
            Assert.True(atualizacaoProduto.Sucesso, atualizacaoProduto.Mensagem);
        }

        var produtoAntesDaEdicao = await EstoqueHelper.ObterProdutoEstoqueAsync(fabrica, produtoId);
        Assert.Equal(40, produtoAntesDaEdicao.UnidadesPorPacote);
        Assert.Equal(60, produtoAntesDaEdicao.SaldoUnidades);
        Assert.Equal(1, produtoAntesDaEdicao.PacotesFechados);
        Assert.Equal(20, produtoAntesDaEdicao.UnidadesAvulsas);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
            var mantendoSnapshot = await servico.AtualizarAsync(
                movimentacaoId,
                new DadosMovimentacao(
                    produtoId,
                    TipoMovimentacao.Entrada,
                    EmbalagemMovimentacao.Pacote,
                    2,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    ValorReais: 50m,
                    Motivo: "Só valor e motivo"));

            Assert.True(mantendoSnapshot.Sucesso, mantendoSnapshot.Mensagem);
        }

        var movimentacao = await ObterMovimentacaoAsync(fabrica, movimentacaoId);
        Assert.NotNull(movimentacao);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(5000, movimentacao.ValorCentavos);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
            var recalculandoSnapshot = await servico.AtualizarAsync(
                movimentacaoId,
                new DadosMovimentacao(
                    produtoId,
                    TipoMovimentacao.Entrada,
                    EmbalagemMovimentacao.Pacote,
                    3,
                    DateTimeOffset.UtcNow.AddHours(-1),
                    ValorReais: 50m,
                    Motivo: "Só valor e motivo"));

            Assert.True(recalculandoSnapshot.Sucesso, recalculandoSnapshot.Mensagem);
        }

        movimentacao = await ObterMovimentacaoAsync(fabrica, movimentacaoId);
        Assert.NotNull(movimentacao);
        Assert.Equal(120, movimentacao.QuantidadeUnidades);
        Assert.Equal(120, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task CriarMovimentacaoRejeitaDataFuturaUsuarioAusenteEValorNegativo()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        var dataFutura = await EstoqueHelper.TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1,
            dataHora: DateTimeOffset.UtcNow.AddMinutes(5));

        Assert.False(dataFutura.Sucesso);
        Assert.Equal(CodigosErro.DataHoraFutura, dataFutura.Codigo);

        var valorNegativo = await EstoqueHelper.TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1,
            valorReais: -0.01m);

        Assert.False(valorNegativo.Sucesso);
        Assert.Equal(CodigosErro.DadosInvalidos, valorNegativo.Codigo);

        usuarioAtual.UsuarioId = null;

        var semUsuario = await EstoqueHelper.TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        Assert.False(semUsuario.Sucesso);
        Assert.Equal(CodigosErro.UsuarioNaoIdentificado, semUsuario.Codigo);
        Assert.Equal(0, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));

        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var arredondamento = await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1,
            valorReais: 12.345m);

        var movimentacao = await ObterMovimentacaoAsync(fabrica, arredondamento);
        Assert.NotNull(movimentacao);
        Assert.Equal(1235, movimentacao.ValorCentavos);
    }

    [Fact]
    public async Task ProdutoComMovimentacaoNaoPodeSerExcluido()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        using var escopo = fabrica.Services.CreateScope();
        var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
        var exclusao = await servicoProdutos.ExcluirAsync(produtoId);

        Assert.False(exclusao.Sucesso);
        Assert.Equal(CodigosErro.ProdutoEmUso, exclusao.Codigo);
        Assert.NotNull(await servicoProdutos.ObterAsync(produtoId));
    }

    [Fact]
    public async Task EditarEExcluirMovimentacaoInexistenteRetornaNaoEncontrada()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        var inexistente = Guid.NewGuid();

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

        var atualizacao = await servico.AtualizarAsync(
            inexistente,
            new DadosMovimentacao(
                produtoId,
                TipoMovimentacao.Entrada,
                EmbalagemMovimentacao.Unidade,
                1,
                DateTimeOffset.UtcNow.AddHours(-1),
                null,
                null));

        var exclusao = await servico.ExcluirAsync(inexistente);

        Assert.False(atualizacao.Sucesso);
        Assert.Equal(CodigosErro.MovimentacaoNaoEncontrada, atualizacao.Codigo);
        Assert.False(exclusao.Sucesso);
        Assert.Equal(CodigosErro.MovimentacaoNaoEncontrada, exclusao.Codigo);
    }

    private static async Task<MovimentacaoDto?> ObterMovimentacaoAsync(
        FabricaAplicacao fabrica,
        Guid id)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
        return await servico.ObterAsync(id);
    }
}