using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Domain.Tests.Entidades;

public class MarcaTests
{
    [Fact]
    public void MarcaNovaIniciaAtiva()
    {
        var marca = new Marca("Pampers");

        Assert.True(marca.Ativo);
    }

    [Fact]
    public void MarcaGeraIdentificadorVersao7()
    {
        var marca = new Marca("Pampers");

        Assert.NotEqual(Guid.Empty, marca.Id);
        Assert.Equal(7, marca.Id.Version);
    }

    [Fact]
    public void CriarMarcaNormalizaNomeComEspacos()
    {
        var marca = new Marca("  Pampers  ");

        Assert.Equal("Pampers", marca.Nome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CriarMarcaSemNomeLancaDomainException(string nome)
    {
        Assert.Throws<DomainException>(() => new Marca(nome));
    }

    [Fact]
    public void CriarMarcaComNomeNoLimiteAceita()
    {
        var nome = new string('a', Marca.TamanhoMaximoNome);

        var marca = new Marca(nome);

        Assert.Equal(nome, marca.Nome);
    }

    [Fact]
    public void CriarMarcaComNomeAcimaDoLimiteLancaDomainException()
    {
        var nome = new string('a', Marca.TamanhoMaximoNome + 1);

        Assert.Throws<DomainException>(() => new Marca(nome));
    }

    [Fact]
    public void RenomearMarcaNormalizaNome()
    {
        var marca = new Marca("Pampers");

        marca.Renomear("  Huggies  ");

        Assert.Equal("Huggies", marca.Nome);
    }

    [Fact]
    public void RenomearMarcaSemNomeLancaDomainException()
    {
        var marca = new Marca("Pampers");

        Assert.Throws<DomainException>(() => marca.Renomear(" "));
    }

    [Fact]
    public void DesativarEReativarMarcaAlteraEstado()
    {
        var marca = new Marca("Pampers");

        marca.Desativar();

        Assert.False(marca.Ativo);

        marca.Reativar();

        Assert.True(marca.Ativo);
    }
}