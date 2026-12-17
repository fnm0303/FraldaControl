namespace FraldaControl.Application.DTOs;

/// <summary>
/// Configuração de estoque de um produto com os limites efetivos (próprios ou
/// herdados dos padrões globais).
/// </summary>
public sealed record ConfiguracaoProdutoDto(
    Guid ProdutoId,
    string Descricao,
    string MarcaNome,
    string TamanhoDescricao,
    bool Ativo,
    int EstoqueMinimoEfetivo,
    int EstoqueIdealEfetivo,
    bool PossuiConfiguracao,
    int? EstoqueMinimoProprio,
    int? EstoqueIdealProprio);