using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.Persistence;

public static class MigracaoBanco
{
    private const int Tentativas = 5;

    public static async Task AplicarAsync(IServiceProvider servicos, ILogger logger, CancellationToken cancellationToken = default)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        for (var tentativa = 1; tentativa <= Tentativas; tentativa++)
        {
            try
            {
                await banco.Database.MigrateAsync(cancellationToken);

                // O EF Core cria bancos SQLite em WAL por padrão. A DT-12 define journal
                // padrão (delete), pois WAL não é confiável no filesystem de rede da Azure.
                await banco.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = 'delete';", cancellationToken);

                logger.LogInformation("Migrations aplicadas com sucesso.");
                return;
            }
            catch (Exception excecao)
            {
                if (tentativa == Tentativas)
                {
                    logger.LogCritical(excecao, "Falha ao aplicar migrations após {Tentativas} tentativas. A inicialização será encerrada.", Tentativas);
                    throw;
                }

                var espera = TimeSpan.FromSeconds(Math.Pow(2, tentativa));
                logger.LogWarning(
                    excecao,
                    "Falha ao aplicar migrations (tentativa {Tentativa}/{Tentativas}). Nova tentativa em {Espera}.",
                    tentativa,
                    Tentativas,
                    espera);

                await Task.Delay(espera, cancellationToken);
            }
        }
    }
}