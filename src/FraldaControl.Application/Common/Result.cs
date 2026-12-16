namespace FraldaControl.Application.Common;

/// <summary>
/// Resultado de uma operação de aplicação, com código estável para testes e
/// mensagem em português para o usuário (DT-07 e DT-26).
/// </summary>
public class Result
{
    protected Result(bool sucesso, string codigo, string mensagem)
    {
        Sucesso = sucesso;
        Codigo = codigo;
        Mensagem = mensagem;
    }

    public bool Sucesso { get; }

    public string Codigo { get; }

    public string Mensagem { get; }

    public static Result Ok() => new(true, string.Empty, string.Empty);

    public static Result<T> Ok<T>(T valor) => new(valor);

    public static Result Falha(string codigo, string mensagem) => new(false, codigo, mensagem);

    public static Result<T> Falha<T>(string codigo, string mensagem) => new(codigo, mensagem);
}