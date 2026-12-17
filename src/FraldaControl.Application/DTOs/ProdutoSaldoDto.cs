namespace FraldaControl.Application.DTOs;

/// <summary>
/// Proje��o de leitura de um produto com o saldo derivado das movimenta��es.
/// A situa��o e os limites globais s�o aplicados pelo servi�o de consulta.
/// </summary>
public sealed record ProdutoSaldoDto(
    Guid Id,
    string Descricao,
    Guid MarcaId,
    string MarcaNome,
    Guid TamanhoId,
    string TamanhoDescricao,
    int UnidadesPorPacote,
    bool Ativo,
    int SaldoUnidades,
    bool PossuiMovimentacoes,
    int? EstoqueMinimoProprio,
    int? EstoqueIdealProprio);