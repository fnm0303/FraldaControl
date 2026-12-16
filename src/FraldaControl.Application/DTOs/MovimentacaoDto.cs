using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

public sealed record MovimentacaoDto(
    Guid Id,
    Guid ProdutoId,
    string ProdutoDescricao,
    string MarcaNome,
    string TamanhoDescricao,
    bool ProdutoAtivo,
    int UnidadesPorPacote,
    TipoMovimentacao Tipo,
    EmbalagemMovimentacao Embalagem,
    int Quantidade,
    int QuantidadeUnidades,
    DateTimeOffset DataHora,
    long? ValorCentavos,
    string? Motivo,
    Guid RegistradoPorUsuarioId,
    string RegistradoPorUsuarioNome);