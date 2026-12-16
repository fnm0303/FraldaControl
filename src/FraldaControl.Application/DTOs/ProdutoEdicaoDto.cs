namespace FraldaControl.Application.DTOs;

/// <summary>
/// Dados de um produto usados no formulário de edição. Os nomes de marca e
/// tamanho não são necessários porque os selects carregam as opções.
/// </summary>
public sealed record ProdutoEdicaoDto(
    Guid Id,
    string Descricao,
    Guid MarcaId,
    Guid TamanhoId,
    int UnidadesPorPacote,
    bool Ativo);