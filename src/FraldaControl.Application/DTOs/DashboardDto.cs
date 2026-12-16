namespace FraldaControl.Application.DTOs;

public sealed record DashboardDto(
    long TotalUnidadesEmEstoque,
    int ProdutosAtivos,
    int ProdutosCriticos,
    int ProdutosAtencao,
    IReadOnlyList<ItemReposicaoDto> PrecisaRepor,
    IReadOnlyList<MovimentacaoDto> UltimasMovimentacoes);