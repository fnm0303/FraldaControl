using FraldaControl.Application.Abstractions;
using FraldaControl.Infrastructure.Persistence;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.CopiasBanco;

/// <summary>
/// Gera um snapshot antes das migrations quando o banco já existe, garantindo
/// uma cópia consistente antes de cada deploy ou reinício da aplicação.
/// </summary>
public static class BackupInicializacao
{
    public static async Task ExecutarAsync(
        IServiceProvider servicos,
        string connectionString,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!PreparacaoBanco.BancoExiste(connectionString))
        {
            return;
        }

        try
        {
            var backup = servicos.GetRequiredService<IBackupBancoService>();
            var resultado = await backup.GerarAsync("pre-deploy", cancellationToken);

            if (resultado.Sucesso && resultado.Valor is not null)
            {
                logger.LogInformation(
                    "Backup de pré-deploy criado em {CaminhoArquivo}.",
                    resultado.Valor.CaminhoArquivo);
            }
            else
            {
                logger.LogWarning(
                    "Não foi possível criar o backup de pré-deploy: {Mensagem}",
                    resultado.Mensagem);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception excecao)
        {
            logger.LogWarning(
                excecao,
                "Falha ao criar o backup de pré-deploy. A inicialização continuará.");
        }
    }
}