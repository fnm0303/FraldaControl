namespace FraldaControl.Application.Abstractions.Persistencia;

/// <summary>
/// Confirma as alterações pendentes no banco. Cada caso de uso chama
/// <see cref="SalvarAlteracoesAsync"/> uma única vez, no fim da operação.
/// </summary>
public interface IUnidadeDeTrabalho
{
    Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}