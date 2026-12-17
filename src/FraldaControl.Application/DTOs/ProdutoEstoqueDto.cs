using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

public sealed record ProdutoEstoqueDto(
    Guid Id,
    string Descricao,
    Guid MarcaId,
    string MarcaNome,
    Guid TamanhoId,
    string TamanhoDescricao,
    int UnidadesPorPacote,
    bool Ativo,
    int SaldoUnidades,
    int PacotesFechados,
    int UnidadesAvulsas,
    int EstoqueMinimo,
    int EstoqueIdeal,
    SituacaoEstoque? Situacao,
    bool PossuiMovimentacoes,
    bool PossuiConfiguracao);