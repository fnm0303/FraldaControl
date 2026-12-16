using System.Net;

using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Infraestrutura;

internal static class HttpTestes
{
    public const string SenhaPadrao = "SenhaTeste123";

    public static HttpClient CriarCliente(FabricaAplicacao fabrica)
    {
        return fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public static async Task CriarUsuarioAsync(FabricaAplicacao fabrica, string email, string papel)
    {
        using var escopo = fabrica.Services.CreateScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var usuario = new ApplicationUser("Usuário de Teste", email, TimeProvider.System.GetUtcNow());

        var criacao = await gerenciador.CreateAsync(usuario, SenhaPadrao);
        Assert.True(criacao.Succeeded, string.Join(" ", criacao.Errors.Select(erro => erro.Description)));

        var atribuicao = await gerenciador.AddToRoleAsync(usuario, papel);
        Assert.True(atribuicao.Succeeded, string.Join(" ", atribuicao.Errors.Select(erro => erro.Description)));
    }

    public static async Task EntrarAsync(HttpClient cliente, string email, string? senha = null)
    {
        var token = await ObterTokenAsync(cliente, "/conta/login");

        using var conteudo = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Senha"] = senha ?? SenhaPadrao,
            ["__RequestVerificationToken"] = token
        });

        using var resposta = await cliente.PostAsync("/conta/login", conteudo);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/", Caminho(resposta));
    }

    public static string? Caminho(HttpResponseMessage resposta)
    {
        var location = resposta.Headers.Location;

        if (location is null)
        {
            return null;
        }

        var absoluta = location.IsAbsoluteUri ? location : new Uri(new Uri("https://localhost"), location);
        return absoluta.AbsolutePath;
    }

    public static async Task<string> ObterTokenAsync(HttpClient cliente, string url)
    {
        using var resposta = await cliente.GetAsync(url);
        resposta.EnsureSuccessStatusCode();

        return ExtrairTokenAntiforgery(await LerHtmlAsync(resposta));
    }

    public static async Task<string> LerHtmlAsync(HttpResponseMessage resposta)
    {
        return WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());
    }

    public static async Task<HttpResponseMessage> PostFormularioAsync(
        HttpClient cliente,
        string url,
        string token,
        IDictionary<string, string> campos)
    {
        var dados = new Dictionary<string, string>(campos)
        {
            ["__RequestVerificationToken"] = token
        };

        return await cliente.PostAsync(url, new FormUrlEncodedContent(dados));
    }

    public static string ExtrairTokenAntiforgery(string html)
    {
        const string marcador = "name=\"__RequestVerificationToken\"";
        var indice = html.IndexOf(marcador, StringComparison.Ordinal);
        Assert.True(indice >= 0, "Token antiforgery não encontrado na página.");

        var inicioTag = html.LastIndexOf("<input", indice, StringComparison.Ordinal);
        var fimTag = html.IndexOf('>', indice);
        var tag = html[inicioTag..fimTag];

        const string marcadorValor = "value=\"";
        var inicioValor = tag.IndexOf(marcadorValor, StringComparison.Ordinal) + marcadorValor.Length;
        var fimValor = tag.IndexOf('"', inicioValor);

        return WebUtility.HtmlDecode(tag[inicioValor..fimValor]);
    }
}