using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.DTOs;

public sealed record ItemReposicaoDto(
    Guid ProdutoId,
    string ProdutoDescricao,
    string MarcaNome,
    string TamanhoDescricao,
    int UnidadesPorPacote,
    int SaldoUnidades,
    int PacotesFechados,
    int UnidadesAvulsas,
    int EstoqueMinimo,
    int EstoqueIdeal,
    SituacaoEstoque Situacao);