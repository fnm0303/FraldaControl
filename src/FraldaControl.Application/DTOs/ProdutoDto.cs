namespace FraldaControl.Application.DTOs;

public sealed record ProdutoDto(
    Guid Id,
    string Descricao,
    Guid MarcaId,
    string MarcaNome,
    Guid TamanhoId,
    string TamanhoDescricao,
    int UnidadesPorPacote,
    bool Ativo);