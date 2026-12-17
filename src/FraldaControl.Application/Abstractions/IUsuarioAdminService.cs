using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;

namespace FraldaControl.Application.Abstractions;

public interface IUsuarioAdminService
{
    Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(CancellationToken cancellationToken = default);

    Task<Result<Guid>> CriarAsync(
        string nomeCompleto,
        string email,
        string senha,
        string papel,
        CancellationToken cancellationToken = default);

    Task<Result> DesativarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result> ReativarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result> RedefinirSenhaAsync(Guid id, string novaSenha, CancellationToken cancellationToken = default);
}