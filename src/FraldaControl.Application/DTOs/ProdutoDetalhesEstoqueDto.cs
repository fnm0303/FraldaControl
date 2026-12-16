namespace FraldaControl.Application.DTOs;

public sealed record ProdutoDetalhesEstoqueDto(
    ProdutoEstoqueDto Produto,
    IReadOnlyList<MovimentacaoDto> Historico);