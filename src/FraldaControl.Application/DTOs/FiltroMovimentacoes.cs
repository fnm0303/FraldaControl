using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

/// <summary>
/// Filtros da listagem de movimenta��es. O per�odo usa limites em UTC, com
/// in�cio inclusivo e fim exclusivo. <c>Pagina</c> � baseada em 1.
/// </summary>
public sealed record FiltroMovimentacoes(
    Guid? ProdutoId = null,
    TipoMovimentacao? Tipo = null,
    DateTimeOffset? InicioUtc = null,
    DateTimeOffset? FimUtc = null,
    Guid? UsuarioId = null,
    int Pagina = 1);