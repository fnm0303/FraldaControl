using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Domain.Tests.Entidades;

public class ProdutoTests
{
    private static readonly Guid MarcaId = Guid.CreateVersion7();

    private static readonly Guid TamanhoId = Guid.CreateVersion7();

    [Fact]
    public void ProdutoNovoIniciaAtivo()
    {
        var produto = CriarProduto();

        Assert.True(produto.Ativo);
    }

    [Fact]
    public void ProdutoGeraIdentificadorVersao7()
    {
        var produto = CriarProduto();

        Assert.NotEqual(Guid.Empty, produto.Id);
        Assert.Equal(7, produto.Id.Version);
    }

    [Fact]
    public void CriarProdutoNormalizaDescricaoComEspacos()
    {
        var produto = CriarProduto("  Pampers Premium Care  ");

        Assert.Equal("Pampers Premium Care", produto.Descricao);
        Assert.Equal(MarcaId, produto.MarcaId);
        Assert.Equal(TamanhoId, produto.TamanhoId);
        Assert.Equal(30, produto.UnidadesPorPacote);
    }

    [Fact]
    public void CriarProdutoSemMarcaLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new Produto(Guid.Empty, TamanhoId, "Pampers", 30));
    }

    [Fact]
    public void CriarProdutoSemTamanhoLancaDomainException()
    {
        Assert.Throws<DomainException>(() => new Produto(MarcaId, Guid.Empty, "Pampers", 30));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CriarProdutoSemDescricaoLancaDomainException(string descricao)
    {
        Assert.Throws<DomainException>(() => new Produto(MarcaId, TamanhoId, descricao, 30));
    }

    [Fact]
    public void CriarProdutoComDescricaoNoLimiteAceita()
    {
        var descricao = new string('a', Produto.TamanhoMaximoDescricao);

        var produto = CriarProduto(descricao);

        Assert.Equal(descricao, produto.Descricao);
    }

    [Fact]
    public void CriarProdutoComDescricaoAcimaDoLimiteLancaDomainException()
    {
        var descricao = new string('a', Produto.TamanhoMaximoDescricao + 1);

        Assert.Throws<DomainException>(() => new Produto(MarcaId, TamanhoId, descricao, 30));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(201)]
    public void CriarProdutoComUnidadesPorPacoteForaDaFaixaLancaDomainException(int unidades)
    {
        Assert.Throws<DomainException>(() => new Produto(MarcaId, TamanhoId, "Pampers", unidades));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    public void CriarProdutoComUnidadesPorPacoteNoLimiteAceita(int unidades)
    {
        var produto = CriarProduto(unidadesPorPacote: unidades);

        Assert.Equal(unidades, produto.UnidadesPorPacote);
    }

    [Fact]
    public void AtualizarProdutoAlteraDados()
    {
        var produto = CriarProduto();
        var novaMarcaId = Guid.CreateVersion7();
        var novoTamanhoId = Guid.CreateVersion7();

        produto.Atualizar(novaMarcaId, novoTamanhoId, "  Huggies Supreme  ", 40);

        Assert.Equal(novaMarcaId, produto.MarcaId);
        Assert.Equal(novoTamanhoId, produto.TamanhoId);
        Assert.Equal("Huggies Supreme", produto.Descricao);
        Assert.Equal(40, produto.UnidadesPorPacote);
    }

    [Fact]
    public void AtualizarProdutoComUnidadesInvalidasLancaDomainException()
    {
        var produto = CriarProduto();

        Assert.Throws<DomainException>(() => produto.Atualizar(MarcaId, TamanhoId, "Pampers", 0));
    }

    [Fact]
    public void DesativarEReativarProdutoAlteraEstado()
    {
        var produto = CriarProduto();

        produto.Desativar();

        Assert.False(produto.Ativo);

        produto.Reativar();

        Assert.True(produto.Ativo);
    }

    private static Produto CriarProduto(string descricao = "Pampers Premium Care", int unidadesPorPacote = 30)
    {
        return new Produto(MarcaId, TamanhoId, descricao, unidadesPorPacote);
    }
}