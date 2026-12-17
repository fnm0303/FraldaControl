using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Web.ViewModels.Movimentacoes;

public class MovimentacaoListaViewModel
{
    public PaginaMovimentacoesDto Pagina { get; init; } = new([], 1, 50, 0);

    public IReadOnlyList<ProdutoEstoqueDto> Produtos { get; init; } = [];

    public IReadOnlyList<UsuarioOpcaoDto> Usuarios { get; init; } = [];

    public Guid? ProdutoId { get; init; }

    public TipoMovimentacao? Tipo { get; init; }

    public DateOnly? Inicio { get; init; }

    public DateOnly? Fim { get; init; }

    public Guid? UsuarioId { get; init; }

    public bool TemFiltro =>
        ProdutoId is not null
        || Tipo is not null
        || Inicio is not null
        || Fim is not null
        || UsuarioId is not null;
}