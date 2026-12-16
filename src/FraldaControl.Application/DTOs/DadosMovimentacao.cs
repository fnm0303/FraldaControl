using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

/// <summary>
/// Dados de entrada de uma movimenta��o. <c>DataHoraUtc</c> deve chegar
/// convertida da Web; <c>ValorReais</c> � convertido para centavos na aplica��o.
/// </summary>
public sealed record DadosMovimentacao(
    Guid ProdutoId,
    TipoMovimentacao Tipo,
    EmbalagemMovimentacao Embalagem,
    int Quantidade,
    DateTimeOffset DataHoraUtc,
    decimal? ValorReais,
    string? Motivo);