using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Cadastros;

public class AuditoriaTests
{
    [Fact]
    public async Task SalvarPreencheAuditoriaEmUtc()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        var marca = new Marca("Auditada");
        banco.Marcas.Add(marca);

        await banco.SaveChangesAsync();

        Assert.NotEqual(default, marca.CriadoEm);
        Assert.Equal(TimeSpan.Zero, marca.CriadoEm.Offset);
        Assert.Equal(marca.CriadoEm, marca.AtualizadoEm);
    }

    [Fact]
    public async Task AtualizarPreservaCriadoEmEPreencheAtualizadoEm()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        var marca = new Marca("Auditada");
        banco.Marcas.Add(marca);
        await banco.SaveChangesAsync();
        var criadoEm = marca.CriadoEm;

        marca.Renomear("Auditada Atualizada");
        await banco.SaveChangesAsync();

        Assert.Equal(criadoEm, marca.CriadoEm);
        Assert.True(marca.AtualizadoEm >= criadoEm);
        Assert.Equal(TimeSpan.Zero, marca.AtualizadoEm.Offset);
    }
}