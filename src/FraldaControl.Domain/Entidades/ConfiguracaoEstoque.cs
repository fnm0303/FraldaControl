using FraldaControl.Domain.Comum;

namespace FraldaControl.Domain.Entidades;

public class ConfiguracaoEstoque : IEntidadeAtualizavel
{
    // Construtor sem parâmetros usado apenas pela materialização do EF Core.
    protected ConfiguracaoEstoque()
    {
    }

    public ConfiguracaoEstoque(Guid produtoId, int estoqueMinimo, int estoqueIdeal)
    {
        Id = Guid.CreateVersion7();
        DefinirProduto(produtoId);
        DefinirLimites(estoqueMinimo, estoqueIdeal);
    }

    public Guid Id { get; private set; }

    public Guid ProdutoId { get; private set; }

    public int EstoqueMinimo { get; private set; }

    public int EstoqueIdeal { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public void AtualizarLimites(int estoqueMinimo, int estoqueIdeal)
    {
        DefinirLimites(estoqueMinimo, estoqueIdeal);
    }

    private void DefinirProduto(Guid produtoId)
    {
        if (produtoId == Guid.Empty)
        {
            throw new DomainException("O produto da configuração de estoque é obrigatório.");
        }

        ProdutoId = produtoId;
    }

    private void DefinirLimites(int estoqueMinimo, int estoqueIdeal)
    {
        if (estoqueMinimo < 0)
        {
            throw new DomainException("O estoque mínimo do produto não pode ser negativo.");
        }

        if (estoqueIdeal < estoqueMinimo)
        {
            throw new DomainException("O estoque ideal do produto deve ser maior ou igual ao estoque mínimo.");
        }

        EstoqueMinimo = estoqueMinimo;
        EstoqueIdeal = estoqueIdeal;
    }
}