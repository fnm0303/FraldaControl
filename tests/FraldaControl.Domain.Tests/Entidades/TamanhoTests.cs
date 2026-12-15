using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Domain.Tests.Entidades;

public class TamanhoTests
{
    [Fact]
    public void TamanhoNovoIniciaAtivo()
    {
        var tamanho = new Tamanho("M", 3);

        Assert.True(tamanho.Ativo);
    }

    [Fact]
    public void TamanhoGeraIdentificadorVersao7()
    {
        var tamanho = new Tamanho("M", 3);

        Assert.NotEqual(Guid.Empty, tamanho.Id);
        Assert.Equal(7, tamanho.Id.Version);
    }

    [Fact]
    public void CriarTamanhoNormalizaDescricaoComEspacos()
    {
        var tamanho = new Tamanho("  RN  ", 1);

        Assert.Equal("RN", tamanho.Descricao);
        Assert.Equal(1, tamanho.Ordem);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CriarTamanhoSemDescricaoLancaDomainException(string descricao)
    {
        Assert.Throws<DomainException>(() => new Tamanho(descricao, 1));
    }

    [Fact]
    public void CriarTamanhoComDescricaoNoLimiteAceita()
    {
        var descricao = new string('a', Tamanho.TamanhoMaximoDescricao);

        var tamanho = new Tamanho(descricao, 1);

        Assert.Equal(descricao, tamanho.Descricao);
    }

    [Fact]
    public void CriarTamanhoComDescricaoAcimaDoLimiteLancaDomainException()
    {
        var descricao = new string('a', Tamanho.TamanhoMaximoDescricao + 1);

        Assert.Throws<DomainException>(() => new Tamanho(descricao, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CriarTamanhoComOrdemInvalidaLancaDomainException(int ordem)
    {
        Assert.Throws<DomainException>(() => new Tamanho("M", ordem));
    }

    [Fact]
    public void AtualizarTamanhoAlteraDescricaoEOrdem()
    {
        var tamanho = new Tamanho("P", 2);

        tamanho.Atualizar("  M  ", 3);

        Assert.Equal("M", tamanho.Descricao);
        Assert.Equal(3, tamanho.Ordem);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("M", 0)]
    public void AtualizarTamanhoComDadosInvalidosLancaDomainException(string descricao, int ordem)
    {
        var tamanho = new Tamanho("P", 2);

        Assert.Throws<DomainException>(() => tamanho.Atualizar(descricao, ordem));
    }

    [Fact]
    public void DesativarEReativarTamanhoAlteraEstado()
    {
        var tamanho = new Tamanho("M", 3);

        tamanho.Desativar();

        Assert.False(tamanho.Ativo);

        tamanho.Reativar();

        Assert.True(tamanho.Ativo);
    }
}