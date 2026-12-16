using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Domain.Tests.Entidades;

public class ConfiguracaoGlobalTests
{
    [Fact]
    public void ConfiguracaoGlobalIniciaComIdentificadorFixoEPadroes()
    {
        var configuracao = new ConfiguracaoGlobal();

        Assert.Equal(ConfiguracaoGlobal.IdFixo, configuracao.Id);
        Assert.NotEqual(Guid.Empty, configuracao.Id);
        Assert.Equal(20, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(50, configuracao.EstoqueIdealPadrao);
        Assert.Equal(ConfiguracaoGlobal.EstoqueMinimoInicial, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(ConfiguracaoGlobal.EstoqueIdealInicial, configuracao.EstoqueIdealPadrao);
    }

    [Fact]
    public void AtualizarLimitesAlteraValores()
    {
        var configuracao = new ConfiguracaoGlobal();

        configuracao.AtualizarLimites(15, 45);

        Assert.Equal(15, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(45, configuracao.EstoqueIdealPadrao);
    }

    [Fact]
    public void AtualizarLimitesComMinimoNegativoLancaDomainException()
    {
        var configuracao = new ConfiguracaoGlobal();

        Assert.Throws<DomainException>(() => configuracao.AtualizarLimites(-1, 50));
        Assert.Equal(20, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(50, configuracao.EstoqueIdealPadrao);
    }

    [Fact]
    public void AtualizarLimitesComIdealMenorQueMinimoLancaDomainException()
    {
        var configuracao = new ConfiguracaoGlobal();

        Assert.Throws<DomainException>(() => configuracao.AtualizarLimites(30, 29));
        Assert.Equal(20, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(50, configuracao.EstoqueIdealPadrao);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 10)]
    public void AtualizarLimitesComIdealIgualAoMinimoAceita(int minimo, int ideal)
    {
        var configuracao = new ConfiguracaoGlobal();

        configuracao.AtualizarLimites(minimo, ideal);

        Assert.Equal(minimo, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(ideal, configuracao.EstoqueIdealPadrao);
    }
}