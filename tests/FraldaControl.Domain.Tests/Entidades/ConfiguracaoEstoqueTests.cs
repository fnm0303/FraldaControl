using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Domain.Tests.Entidades;

public class ConfiguracaoEstoqueTests
{
    [Fact]
    public void ConfiguracaoEstoqueIniciaComValoresInformados()
    {
        var produtoId = Guid.NewGuid();

        var configuracao = new ConfiguracaoEstoque(produtoId, 10, 30);

        Assert.NotEqual(Guid.Empty, configuracao.Id);
        Assert.Equal(produtoId, configuracao.ProdutoId);
        Assert.Equal(10, configuracao.EstoqueMinimo);
        Assert.Equal(30, configuracao.EstoqueIdeal);
    }

    [Fact]
    public void ConfiguracaoEstoqueComProdutoVazioLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new ConfiguracaoEstoque(Guid.Empty, 10, 30));
    }

    [Fact]
    public void ConfiguracaoEstoqueComMinimoNegativoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new ConfiguracaoEstoque(Guid.NewGuid(), -1, 30));
    }

    [Fact]
    public void ConfiguracaoEstoqueComIdealMenorQueMinimoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new ConfiguracaoEstoque(Guid.NewGuid(), 30, 29));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 10)]
    public void ConfiguracaoEstoqueComIdealIgualAoMinimoAceita(int minimo, int ideal)
    {
        var configuracao = new ConfiguracaoEstoque(Guid.NewGuid(), minimo, ideal);

        Assert.Equal(minimo, configuracao.EstoqueMinimo);
        Assert.Equal(ideal, configuracao.EstoqueIdeal);
    }

    [Fact]
    public void AtualizarLimitesAlteraValores()
    {
        var configuracao = new ConfiguracaoEstoque(Guid.NewGuid(), 10, 30);

        configuracao.AtualizarLimites(15, 45);

        Assert.Equal(15, configuracao.EstoqueMinimo);
        Assert.Equal(45, configuracao.EstoqueIdeal);
    }

    [Fact]
    public void AtualizarLimitesComMinimoNegativoLancaDomainException()
    {
        var configuracao = new ConfiguracaoEstoque(Guid.NewGuid(), 10, 30);

        Assert.Throws<DomainException>(() => configuracao.AtualizarLimites(-1, 30));
        Assert.Equal(10, configuracao.EstoqueMinimo);
        Assert.Equal(30, configuracao.EstoqueIdeal);
    }

    [Fact]
    public void AtualizarLimitesComIdealMenorQueMinimoLancaDomainException()
    {
        var configuracao = new ConfiguracaoEstoque(Guid.NewGuid(), 10, 30);

        Assert.Throws<DomainException>(() => configuracao.AtualizarLimites(40, 39));
        Assert.Equal(10, configuracao.EstoqueMinimo);
        Assert.Equal(30, configuracao.EstoqueIdeal);
    }
}