using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Domain.Tests.Entidades;

public class MovimentacaoEstoqueTests
{
    private static readonly Guid ProdutoId = Guid.CreateVersion7();

    private static readonly Guid UsuarioId = Guid.CreateVersion7();

    private static readonly DateTimeOffset Agora = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset DataHora = Agora.AddHours(-1);

    [Fact]
    public void MovimentacaoNovaGeraIdentificadorVersao7EPreencheDados()
    {
        var movimentacao = CriarMovimentacao(motivo: "  compra  ", valorCentavos: 5990);

        Assert.NotEqual(Guid.Empty, movimentacao.Id);
        Assert.Equal(7, movimentacao.Id.Version);
        Assert.Equal(ProdutoId, movimentacao.ProdutoId);
        Assert.Equal(TipoMovimentacao.Entrada, movimentacao.Tipo);
        Assert.Equal(EmbalagemMovimentacao.Pacote, movimentacao.Embalagem);
        Assert.Equal(2, movimentacao.Quantidade);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(DataHora, movimentacao.DataHora);
        Assert.Equal(5990, movimentacao.ValorCentavos);
        Assert.Equal("compra", movimentacao.Motivo);
        Assert.Equal(UsuarioId, movimentacao.RegistradoPorUsuarioId);
        Assert.Equal(60, movimentacao.EfeitoNoSaldo);
    }

    [Theory]
    [InlineData(EmbalagemMovimentacao.Unidade, 5, 30, 5)]
    [InlineData(EmbalagemMovimentacao.Unidade, 1, 30, 1)]
    [InlineData(EmbalagemMovimentacao.Pacote, 2, 30, 60)]
    [InlineData(EmbalagemMovimentacao.Pacote, 1, 1, 1)]
    public void QuantidadeUnidadesConverteConformeEmbalagem(
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int unidadesPorPacote,
        int esperado)
    {
        var movimentacao = CriarMovimentacao(
            embalagem: embalagem,
            quantidade: quantidade,
            unidadesPorPacote: unidadesPorPacote);

        Assert.Equal(esperado, movimentacao.QuantidadeUnidades);
    }

    [Theory]
    [InlineData(TipoMovimentacao.Entrada, 60)]
    [InlineData(TipoMovimentacao.Saida, -60)]
    public void EfeitoNoSaldoRespeitaTipoDaMovimentacao(TipoMovimentacao tipo, int esperado)
    {
        var movimentacao = CriarMovimentacao(tipo: tipo);

        Assert.Equal(esperado, movimentacao.EfeitoNoSaldo);
    }

    [Fact]
    public void MotivoEmBrancoEViraNulo()
    {
        var movimentacao = CriarMovimentacao(motivo: "   ");

        Assert.Null(movimentacao.Motivo);
    }

    [Fact]
    public void DataHoraComOffsetEConvertidaParaUtc()
    {
        var dataHoraLocal = new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.FromHours(-3));

        var movimentacao = CriarMovimentacao(dataHora: dataHoraLocal);

        Assert.Equal(TimeSpan.Zero, movimentacao.DataHora.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero), movimentacao.DataHora);
    }

    [Fact]
    public void CriarMovimentacaoSemProdutoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new MovimentacaoEstoque(
            Guid.Empty,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Pacote,
            1,
            30,
            DataHora,
            null,
            null,
            UsuarioId,
            Agora));
    }

    [Fact]
    public void CriarMovimentacaoSemUsuarioLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new MovimentacaoEstoque(
            ProdutoId,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Pacote,
            1,
            30,
            DataHora,
            null,
            null,
            Guid.Empty,
            Agora));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CriarMovimentacaoComQuantidadeInvalidaLancaDomainException(int quantidade)
    {
        Assert.Throws<DomainException>(() => CriarMovimentacao(quantidade: quantidade));
    }

    [Fact]
    public void CriarMovimentacaoComTipoInvalidoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new MovimentacaoEstoque(
            ProdutoId,
            (TipoMovimentacao)999,
            EmbalagemMovimentacao.Pacote,
            1,
            30,
            DataHora,
            null,
            null,
            UsuarioId,
            Agora));
    }

    [Fact]
    public void CriarMovimentacaoComEmbalagemInvalidaLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new MovimentacaoEstoque(
            ProdutoId,
            TipoMovimentacao.Entrada,
            (EmbalagemMovimentacao)999,
            1,
            30,
            DataHora,
            null,
            null,
            UsuarioId,
            Agora));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(201)]
    public void CriarMovimentacaoComUnidadesPorPacoteInvalidaLancaDomainException(int unidadesPorPacote)
    {
        Assert.Throws<DomainException>(() => CriarMovimentacao(unidadesPorPacote: unidadesPorPacote));
    }

    [Fact]
    public void CriarMovimentacaoComDataFuturaLancaDomainException()
    {
        Assert.Throws<DomainException>(() => CriarMovimentacao(dataHora: Agora.AddSeconds(1)));
    }

    [Fact]
    public void CriarMovimentacaoComValorNegativoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => CriarMovimentacao(valorCentavos: -1));
    }

    [Fact]
    public void CriarMovimentacaoComMotivoNoLimiteAceita()
    {
        var motivo = new string('a', MovimentacaoEstoque.TamanhoMaximoMotivo);

        var movimentacao = CriarMovimentacao(motivo: motivo);

        Assert.Equal(motivo, movimentacao.Motivo);
    }

    [Fact]
    public void CriarMovimentacaoComMotivoAcimaDoLimiteLancaDomainException()
    {
        var motivo = new string('a', MovimentacaoEstoque.TamanhoMaximoMotivo + 1);

        Assert.Throws<DomainException>(() => CriarMovimentacao(motivo: motivo));
    }

    [Fact]
    public void CriarMovimentacaoComQuantidadeQueEstouraInteiroLancaDomainException()
    {
        Assert.Throws<DomainException>(() => CriarMovimentacao(
            quantidade: int.MaxValue,
            unidadesPorPacote: Produto.UnidadesPorPacoteMaximo));
    }

    [Fact]
    public void AtualizarMovimentacaoAlteraCamposERecalculaUnidades()
    {
        var movimentacao = CriarMovimentacao();
        var idOriginal = movimentacao.Id;
        var novoProdutoId = Guid.CreateVersion7();
        var novaDataHora = Agora.AddMinutes(-30);

        movimentacao.Atualizar(
            novoProdutoId,
            TipoMovimentacao.Saida,
            EmbalagemMovimentacao.Unidade,
            4,
            30,
            novaDataHora,
            1200,
            "  consumo  ",
            Agora);

        Assert.Equal(idOriginal, movimentacao.Id);
        Assert.Equal(novoProdutoId, movimentacao.ProdutoId);
        Assert.Equal(TipoMovimentacao.Saida, movimentacao.Tipo);
        Assert.Equal(EmbalagemMovimentacao.Unidade, movimentacao.Embalagem);
        Assert.Equal(4, movimentacao.Quantidade);
        Assert.Equal(4, movimentacao.QuantidadeUnidades);
        Assert.Equal(novaDataHora, movimentacao.DataHora);
        Assert.Equal(1200, movimentacao.ValorCentavos);
        Assert.Equal("consumo", movimentacao.Motivo);
        Assert.Equal(UsuarioId, movimentacao.RegistradoPorUsuarioId);
        Assert.Equal(-4, movimentacao.EfeitoNoSaldo);
    }

    [Fact]
    public void AtualizarApenasDadosNaoQuantitativosPreservaSnapshot()
    {
        var movimentacao = CriarMovimentacao();
        var agoraAtualizado = Agora.AddHours(1);

        movimentacao.Atualizar(
            ProdutoId,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Pacote,
            2,
            40,
            DataHora.AddMinutes(5),
            100,
            "corre��o de valor",
            agoraAtualizado);

        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(DataHora.AddMinutes(5), movimentacao.DataHora);
        Assert.Equal(100, movimentacao.ValorCentavos);
        Assert.Equal("corre��o de valor", movimentacao.Motivo);
    }

    [Fact]
    public void AtualizarQuantidadeRecalculaSnapshotComFatorAtual()
    {
        var movimentacao = CriarMovimentacao();

        movimentacao.Atualizar(
            ProdutoId,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Pacote,
            3,
            40,
            DataHora,
            null,
            null,
            Agora);

        Assert.Equal(120, movimentacao.QuantidadeUnidades);
        Assert.Equal(120, movimentacao.EfeitoNoSaldo);
    }

    [Fact]
    public void AtualizarEmbalagemRecalculaSnapshot()
    {
        var movimentacao = CriarMovimentacao();

        movimentacao.Atualizar(
            ProdutoId,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Unidade,
            2,
            40,
            DataHora,
            null,
            null,
            Agora);

        Assert.Equal(2, movimentacao.QuantidadeUnidades);
    }

    [Fact]
    public void AtualizarTrocandoProdutoRecalculaSnapshotMesmoComMesmaQuantidade()
    {
        var movimentacao = CriarMovimentacao();
        var novoProdutoId = Guid.CreateVersion7();

        movimentacao.Atualizar(
            novoProdutoId,
            TipoMovimentacao.Entrada,
            EmbalagemMovimentacao.Pacote,
            2,
            40,
            DataHora,
            null,
            null,
            Agora);

        Assert.Equal(80, movimentacao.QuantidadeUnidades);
    }

    [Fact]
    public void AtualizarTipoPreservaSnapshot()
    {
        var movimentacao = CriarMovimentacao();

        movimentacao.Atualizar(
            ProdutoId,
            TipoMovimentacao.Saida,
            EmbalagemMovimentacao.Pacote,
            2,
            40,
            DataHora,
            null,
            null,
            Agora);

        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Equal(-60, movimentacao.EfeitoNoSaldo);
    }

    [Fact]
    public void AtualizarComDataFuturaNaoAlteraMovimentacao()
    {
        var movimentacao = CriarMovimentacao();

        Assert.Throws<DomainException>(() => movimentacao.Atualizar(
            ProdutoId,
            TipoMovimentacao.Saida,
            EmbalagemMovimentacao.Unidade,
            5,
            30,
            Agora.AddSeconds(1),
            100,
            "altera��o inv�lida",
            Agora));

        Assert.Equal(TipoMovimentacao.Entrada, movimentacao.Tipo);
        Assert.Equal(2, movimentacao.Quantidade);
        Assert.Equal(60, movimentacao.QuantidadeUnidades);
        Assert.Null(movimentacao.ValorCentavos);
        Assert.Null(movimentacao.Motivo);
    }

    private static MovimentacaoEstoque CriarMovimentacao(
        TipoMovimentacao tipo = TipoMovimentacao.Entrada,
        EmbalagemMovimentacao embalagem = EmbalagemMovimentacao.Pacote,
        int quantidade = 2,
        int unidadesPorPacote = 30,
        DateTimeOffset? dataHora = null,
        long? valorCentavos = null,
        string? motivo = null)
    {
        return new MovimentacaoEstoque(
            ProdutoId,
            tipo,
            embalagem,
            quantidade,
            unidadesPorPacote,
            dataHora ?? DataHora,
            valorCentavos,
            motivo,
            UsuarioId,
            Agora);
    }
}