namespace FraldaControl.Application.DTOs;

/// <summary>
/// Filtros da listagem de produtos. Campos nulos não restringem o resultado.
/// O filtro por situação de estoque entra na Fase 2.
/// </summary>
public sealed record FiltroProdutos(Guid? MarcaId = null, Guid? TamanhoId = null, bool? Ativo = null);