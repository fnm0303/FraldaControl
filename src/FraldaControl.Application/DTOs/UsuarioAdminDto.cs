namespace FraldaControl.Application.DTOs;

public sealed record UsuarioAdminDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string Papel,
    bool Ativo,
    DateTimeOffset CriadoEm);