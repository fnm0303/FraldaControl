using FraldaControl.Application.DTOs;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IUsuarioConsultaRepositorio
{
    Task<IReadOnlyList<UsuarioOpcaoDto>> ListarOpcoesAsync(CancellationToken cancellationToken = default);
}