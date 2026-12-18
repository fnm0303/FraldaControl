using System.Net;

using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FraldaControl.IntegrationTests.Producao;

public class HospedagemTests
{
    [Fact]
    public async Task CabecalhosEncaminhadosSaoAceitosAtrasDoProxy()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://fraldacontrol.test"),
            AllowAutoRedirect = false
        });

        using var requisicao = new HttpRequestMessage(HttpMethod.Get, "/health");
        requisicao.Headers.Add("X-Forwarded-Proto", "https");

        using var resposta = await cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(
            resposta.Headers,
            cabecalho => cabecalho.Key.Equals("Strict-Transport-Security", StringComparison.OrdinalIgnoreCase));
    }
}