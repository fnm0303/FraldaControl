using System.Text.RegularExpressions;

namespace FraldaControl.Web.Middleware;

/// <summary>
/// Propaga um identificador de correlação por requisição: reaproveita o valor
/// enviado em <c>X-Correlation-ID</c> ou gera um novo, devolve no cabeçalho de
/// resposta e inclui em todos os logs da requisição.
/// </summary>
public partial class CorrelationIdMiddleware
{
    public const string Cabecalho = "X-Correlation-ID";

    private readonly RequestDelegate _proximo;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate proximo, ILogger<CorrelationIdMiddleware> logger)
    {
        _proximo = proximo;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        var correlacao = ObterOuGerar(contexto.Request.Headers[Cabecalho].FirstOrDefault());

        contexto.TraceIdentifier = correlacao;
        contexto.Response.Headers[Cabecalho] = correlacao;

        using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlacao }))
        {
            await _proximo(contexto);
        }
    }

    private static string ObterOuGerar(string? valorRecebido)
    {
        if (!string.IsNullOrWhiteSpace(valorRecebido))
        {
            var limpo = CaracteresInvalidos().Replace(valorRecebido.Trim(), string.Empty);
            if (limpo.Length is > 0 and <= 64)
            {
                return limpo;
            }
        }

        return Guid.NewGuid().ToString("N");
    }

    [GeneratedRegex("[^A-Za-z0-9._-]")]
    private static partial Regex CaracteresInvalidos();
}