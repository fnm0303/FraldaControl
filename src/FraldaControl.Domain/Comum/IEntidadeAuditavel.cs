namespace FraldaControl.Domain.Comum;

/// <summary>
/// Contrato das entidades que têm data de criação e de última atualização.
/// Os valores são preenchidos pelo <c>DbContext</c> a partir do <c>TimeProvider</c>
/// no momento da persistência (DT-14).
/// </summary>
public interface IEntidadeAuditavel
{
    DateTimeOffset CriadoEm { get; }

    DateTimeOffset AtualizadoEm { get; }
}