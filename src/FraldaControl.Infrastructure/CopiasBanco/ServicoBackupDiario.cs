using FraldaControl.Application.Abstractions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.CopiasBanco;

public sealed class ServicoBackupDiario : BackgroundService
{
    private readonly IBackupBancoService _backup;
    private readonly IConfiguration _configuracao;
    private readonly IHostEnvironment _ambiente;
    private readonly ILogger<ServicoBackupDiario> _logger;

    public ServicoBackupDiario(
        IBackupBancoService backup,
        IConfiguration configuracao,
        IHostEnvironment ambiente,
        ILogger<ServicoBackupDiario> logger)
    {
        _backup = backup;
        _configuracao = configuracao;
        _ambiente = ambiente;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var ativo = _configuracao.GetValue<bool?>("Backup:DiarioAtivo")
            ?? (!_ambiente.IsDevelopment() && !_ambiente.IsEnvironment("Testing"));

        if (!ativo)
        {
            _logger.LogInformation("Backup diário desabilitado por configuração.");
            return;
        }

        var horas = Math.Max(1, _configuracao.GetValue<int?>("Backup:IntervaloHoras") ?? 24);
        var intervalo = TimeSpan.FromHours(horas);

        using var timer = new PeriodicTimer(intervalo);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var resultado = await _backup.GerarAsync("diario", stoppingToken);

                if (resultado.Sucesso)
                {
                    _logger.LogInformation(
                        "Backup diário gerado em {CaminhoArquivo}.",
                        resultado.Valor?.CaminhoArquivo);
                }
                else
                {
                    _logger.LogWarning(
                        "Não foi possível gerar o backup diário: {Mensagem}",
                        resultado.Mensagem);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception excecao)
            {
                _logger.LogError(excecao, "Falha ao gerar o backup diário.");
            }
        }
    }
}