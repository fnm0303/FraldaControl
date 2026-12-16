using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;
using FraldaControl.Domain.Servicos;

namespace FraldaControl.Domain.Tests.Servicos;

public class AvaliadorEstoqueTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(19)]
    [InlineData(20)]
    public void SaldoMenorOuIgualAoMinimoECritico(int saldo)
    {
        var situacao = AvaliadorEstoque.ObterSituacao(saldo, 20, 50);

        Assert.Equal(SituacaoEstoque.Critico, situacao);
    }

    [Theory]
    [InlineData(21)]
    [InlineData(35)]
    [InlineData(49)]
    public void SaldoEntreMinimoEIdealEAtencao(int saldo)
    {
        var situacao = AvaliadorEstoque.ObterSituacao(saldo, 20, 50);

        Assert.Equal(SituacaoEstoque.Atencao, situacao);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(51)]
    [InlineData(100)]
    public void SaldoMaiorOuIgualAoIdealEOk(int saldo)
    {
        var situacao = AvaliadorEstoque.ObterSituacao(saldo, 20, 50);

        Assert.Equal(SituacaoEstoque.Ok, situacao);
    }

    [Fact]
    public void IdealIgualAoMinimoNaoProduzFaixaDeAtencao()
    {
        Assert.Equal(SituacaoEstoque.Critico, AvaliadorEstoque.ObterSituacao(10, 10, 10));
        Assert.Equal(SituacaoEstoque.Ok, AvaliadorEstoque.ObterSituacao(11, 10, 10));
    }

    [Fact]
    public void MinimoNegativoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => AvaliadorEstoque.ObterSituacao(10, -1, 50));
    }

    [Fact]
    public void IdealMenorQueMinimoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => AvaliadorEstoque.ObterSituacao(10, 20, 19));
    }
}