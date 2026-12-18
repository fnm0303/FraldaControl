using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;

namespace FraldaControl.Application.Abstractions;

/// <summary>
/// Gera cópias consistentes do banco SQLite para backup e aplica a retenção
/// configurada (DT-33).
/// </summary>
public interface IBackupBancoService
{
    Task<Result<BackupBancoDto>> GerarAsync(string prefixo, CancellationToken cancellationToken = default);

    Task<int> LimparAntigosAsync(CancellationToken cancellationToken = default);
}