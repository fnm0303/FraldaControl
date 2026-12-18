using FraldaControl.Application.Abstractions;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.Infrastructure.CopiasBanco;

public static class BackupInfraestrutura
{
    public static IServiceCollection AdicionarBackupFraldaControl(this IServiceCollection servicos)
    {
        servicos.AddSingleton<IBackupBancoService, BackupBancoService>();
        servicos.AddHostedService<ServicoBackupDiario>();

        return servicos;
    }
}