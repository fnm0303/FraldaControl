namespace FraldaControl.Application.Common;

/// <summary>
/// Resultado com valor associado, usado quando a operação bem-sucedida devolve
/// o identificador do registro criado.
/// </summary>
public sealed class Result<T> : Result
{
    internal Result(T valor)
        : base(true, string.Empty, string.Empty)
    {
        Valor = valor;
    }

    internal Result(string codigo, string mensagem)
        : base(false, codigo, mensagem)
    {
    }

    public T? Valor { get; }
}