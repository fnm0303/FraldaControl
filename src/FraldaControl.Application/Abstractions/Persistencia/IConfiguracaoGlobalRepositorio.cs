using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IConfiguracaoGlobalRepositorio
{
    Task<ConfiguracaoGlobal?> ObterAsync(CancellationToken cancellationToken = default);

    Task<ConfiguracaoGlobal?> ObterParaEdicaoAsync(CancellationToken cancellationToken = default);

    void Adicionar(ConfiguracaoGlobal configuracao);
}