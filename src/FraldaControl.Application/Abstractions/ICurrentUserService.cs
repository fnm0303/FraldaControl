namespace FraldaControl.Application.Abstractions;

/// <summary>
/// Identifica o usu�rio autenticado da requisi��o atual sem acoplar a camada
/// de aplica��o ao Identity ou ao HttpContext (DT-08).
/// </summary>
public interface ICurrentUserService
{
    Guid? UsuarioId { get; }
}