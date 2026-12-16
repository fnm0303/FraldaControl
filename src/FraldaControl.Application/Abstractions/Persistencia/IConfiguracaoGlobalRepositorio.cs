using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IConfiguracaoGlobalRepositorio
{
    Task<ConfiguracaoGlobal?> ObterAsync(CancellationToken cancellationToken = default);
}