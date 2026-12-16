using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IMovimentacaoRepositorio
{
    Task<MovimentacaoEstoque?> ObterAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MovimentacaoDto?> ObterDtoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PaginaMovimentacoesDto> ListarAsync(
        FiltroMovimentacoes filtro,
        int tamanhoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ObterSaldoAsync(Guid produtoId, CancellationToken cancellationToken = default);

    Task<bool> ExisteParaProdutoAsync(Guid produtoId, CancellationToken cancellationToken = default);

    void Adicionar(MovimentacaoEstoque movimentacao);

    void Remover(MovimentacaoEstoque movimentacao);
}