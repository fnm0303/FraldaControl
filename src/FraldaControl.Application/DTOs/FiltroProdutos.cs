using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

/// <summary>
/// Filtros da listagem de produtos. Campos nulos n�o restringem o resultado.
/// </summary>
public sealed record FiltroProdutos(
    Guid? MarcaId = null,
    Guid? TamanhoId = null,
    bool? Ativo = null,
    SituacaoEstoque? Situacao = null);