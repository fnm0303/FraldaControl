using FraldaControl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FraldaControl.Infrastructure.Health;

public class VerificacaoBancoDados : IHealthCheck
{
    private readonly FraldaControlDbContext _banco;

    public VerificacaoBancoDados(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _banco.Database.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Healthy("Banco de dados acessível.");
            }

            return HealthCheckResult.Unhealthy("Banco de dados inacessível.");
        }
        catch (Exception excecao)
        {
            return HealthCheckResult.Unhealthy("Falha ao acessar o banco de dados.", excecao);
        }
    }
}