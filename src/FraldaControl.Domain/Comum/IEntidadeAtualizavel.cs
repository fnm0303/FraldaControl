namespace FraldaControl.Domain.Comum;

/// <summary>
/// Contrato das entidades que possuem apenas a data de atualiza��o, preenchida
/// pelo <c>DbContext</c> a partir do <c>TimeProvider</c> no momento da persist�ncia.
/// </summary>
public interface IEntidadeAtualizavel
{
    DateTimeOffset AtualizadoEm { get; }
}