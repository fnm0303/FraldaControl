using FraldaControl.Application.DTOs;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IConsultaEstoqueRepositorio
{
    /// <summary>
    /// Projeta produtos com o saldo derivado e os limites próprios (quando
    /// existirem). A implementação aplica os filtros de marca, tamanho e
    /// status; o filtro de situação é aplicado pelo serviço de consulta após
    /// combinar os limites próprios com os padrões globais.
    /// </summary>
    Task<IReadOnlyList<ProdutoSaldoDto>> ListarProdutosAsync(
        FiltroProdutos filtro,
        CancellationToken cancellationToken = default);

    Task<ProdutoSaldoDto?> ObterProdutoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovimentacaoDto>> ListarUltimasMovimentacoesAsync(
        int quantidade,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovimentacaoDto>> ListarMovimentacoesPorProdutoAsync(
        Guid produtoId,
        CancellationToken cancellationToken = default);
}