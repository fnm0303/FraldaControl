namespace FraldaControl.Application.DTOs;

public sealed record BackupBancoDto(string CaminhoArquivo, string NomeArquivo, DateTimeOffset CriadoEm);