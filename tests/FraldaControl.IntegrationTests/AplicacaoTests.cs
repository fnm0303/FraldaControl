using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FraldaControl.IntegrationTests;

public class AplicacaoTests
{
    [Fact]
    public async Task HealthRespondeHealthy()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var resposta = await cliente.GetAsync("/health");

        resposta.EnsureSuccessStatusCode();
        Assert.Equal("Healthy", await resposta.Content.ReadAsStringAsync());
    }
}