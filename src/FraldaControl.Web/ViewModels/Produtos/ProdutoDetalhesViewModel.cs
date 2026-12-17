using FraldaControl.Application.DTOs;

namespace FraldaControl.Web.ViewModels.Produtos;

public class ProdutoDetalhesViewModel
{
    public ProdutoEstoqueDto Produto { get; init; } = null!;

    public IReadOnlyList<MovimentacaoDto> Historico { get; init; } = [];
}