using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class ExecutorEscritaEstoque : IExecutorEscritaEstoque
{
    private const int Tentativas = 3;

    private const string MensagemBancoOcupado =
        "O banco de dados está ocupado no momento. Tente novamente em instantes.";

    private readonly FraldaControlDbContext _banco;
    private readonly SemaphoreSlim _semaforo;

    public ExecutorEscritaEstoque(FraldaControlDbContext banco, SemaphoreSlim semaforo)
    {
        _banco = banco;
        _semaforo = semaforo;
    }

    public async Task<Result> ExecutarAsync(
        Func<CancellationToken, Task<Result>> operacao,
        CancellationToken cancellationToken = default)
    {
        await _semaforo.WaitAsync(cancellationToken);

        try
        {
            for (var tentativa = 1; ; tentativa++)
            {
                try
                {
                    return await ExecutarTentativaAsync(operacao, cancellationToken);
                }
                catch (SqliteException excecao) when (EhBancoOcupado(excecao))
                {
                    _banco.ChangeTracker.Clear();

                    if (tentativa >= Tentativas)
                    {
                        return Result.Falha(CodigosErro.BancoOcupado, MensagemBancoOcupado);
                    }

                    await Task.Delay(CalcularEspera(tentativa), cancellationToken);
                }
            }
        }
        finally
        {
            _semaforo.Release();
        }
    }

    public async Task<Result<T>> ExecutarAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operacao,
        CancellationToken cancellationToken = default)
    {
        await _semaforo.WaitAsync(cancellationToken);

        try
        {
            for (var tentativa = 1; ; tentativa++)
            {
                try
                {
                    return await ExecutarTentativaAsync(operacao, cancellationToken);
                }
                catch (SqliteException excecao) when (EhBancoOcupado(excecao))
                {
                    _banco.ChangeTracker.Clear();

                    if (tentativa >= Tentativas)
                    {
                        return Result.Falha<T>(CodigosErro.BancoOcupado, MensagemBancoOcupado);
                    }

                    await Task.Delay(CalcularEspera(tentativa), cancellationToken);
                }
            }
        }
        finally
        {
            _semaforo.Release();
        }
    }

    private async Task<TResultado> ExecutarTentativaAsync<TResultado>(
        Func<CancellationToken, Task<TResultado>> operacao,
        CancellationToken cancellationToken)
        where TResultado : Result
    {
        await using var transacao = await _banco.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var resultado = await operacao(cancellationToken);

            if (!resultado.Sucesso)
            {
                await transacao.RollbackAsync(CancellationToken.None);
                _banco.ChangeTracker.Clear();
                return resultado;
            }

            await transacao.CommitAsync(cancellationToken);
            return resultado;
        }
        catch
        {
            await transacao.RollbackAsync(CancellationToken.None);
            _banco.ChangeTracker.Clear();
            throw;
        }
    }

    private static bool EhBancoOcupado(SqliteException excecao)
    {
        return excecao.SqliteErrorCode is 5 or 6;
    }

    private static TimeSpan CalcularEspera(int tentativa)
    {
        return TimeSpan.FromMilliseconds(100 * Math.Pow(2, tentativa - 1));
    }
}