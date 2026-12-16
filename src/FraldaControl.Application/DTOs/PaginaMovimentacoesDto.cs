namespace FraldaControl.Application.DTOs;

public sealed record PaginaMovimentacoesDto(
    IReadOnlyList<MovimentacaoDto> Itens,
    int Pagina,
    int TamanhoPagina,
    int TotalItens)
{
    public int TotalPaginas => TotalItens == 0 ? 1 : (int)Math.Ceiling(TotalItens / (double)TamanhoPagina);

    public bool TemPaginaAnterior => Pagina > 1;

    public bool TemProximaPagina => Pagina < TotalPaginas;
}