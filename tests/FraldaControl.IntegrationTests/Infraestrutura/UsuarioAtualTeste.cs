using FraldaControl.Application.Abstractions;

namespace FraldaControl.IntegrationTests.Infraestrutura;

internal sealed class UsuarioAtualTeste : ICurrentUserService
{
    public Guid? UsuarioId { get; set; }
}