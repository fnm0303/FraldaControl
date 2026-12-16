using FraldaControl.Application.Common;

namespace FraldaControl.Application.Abstractions.Persistencia;

/// <summary>
/// Executa uma escrita de estoque com serialização em processo, transação e
/// retry limitado em <c>SQLITE_BUSY</c> (DT-12). Em falha, desfaz a transação
/// e limpa alterações pendentes antes de devolver o controle.
/// </summary>
public interface IExecutorEscritaEstoque
{
    Task<Result> ExecutarAsync(
        Func<CancellationToken, Task<Result>> operacao,
        CancellationToken cancellationToken = default);

    Task<Result<T>> ExecutarAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operacao,
        CancellationToken cancellationToken = default);
}