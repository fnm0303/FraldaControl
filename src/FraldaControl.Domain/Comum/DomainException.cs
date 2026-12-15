namespace FraldaControl.Domain.Comum;

/// <summary>
/// Violação de uma invariante de domínio. Deve ser capturada na camada de
/// aplicação e convertida em mensagem para o usuário, nunca em erro 500.
/// </summary>
public class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string mensagem)
        : base(mensagem)
    {
    }

    public DomainException(string mensagem, Exception excecaoInterna)
        : base(mensagem, excecaoInterna)
    {
    }
}