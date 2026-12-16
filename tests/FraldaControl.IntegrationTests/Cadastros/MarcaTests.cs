using FraldaControl.Application.Common;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Cadastros;

public class MarcaTests
{
    [Fact]
    public async Task CriarMarcaComNomeDuplicadoSemDiferenciarMaiusculasFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMarcas>();

        Assert.True((await servico.CriarAsync("Pampers")).Sucesso);
        var duplicada = await servico.CriarAsync("  pampers  ");

        Assert.False(duplicada.Sucesso);
        Assert.Equal(CodigosErro.NomeDuplicado, duplicada.Codigo);
    }

    [Fact]
    public async Task AtualizarMarcaParaNomeDeOutraMarcaFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoMarcas>();

        await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var huggiesId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");

        var resultado = await servico.AtualizarAsync(huggiesId, "PAMPERS");

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.NomeDuplicado, resultado.Codigo);
    }

    [Fact]
    public async Task AtualizarMarcaComMesmoNomeEmOutraCaixaSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoMarcas>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");

        var resultado = await servico.AtualizarAsync(marcaId, "pampers");

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        var marca = await servico.ObterAsync(marcaId);
        Assert.NotNull(marca);
        Assert.Equal("pampers", marca.Nome);
    }

    [Fact]
    public async Task BancoRejeitaMarcaDuplicadaSemDiferenciarMaiusculas()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        banco.Marcas.Add(new Marca("Pampers"));
        await banco.SaveChangesAsync();

        banco.Marcas.Add(new Marca("pampers"));

        await Assert.ThrowsAsync<DbUpdateException>(() => banco.SaveChangesAsync());
    }

    [Fact]
    public async Task ExcluirMarcaComProdutosVinculadosFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoMarcas>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId);

        var resultado = await servico.ExcluirAsync(marcaId);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.MarcaEmUso, resultado.Codigo);
        Assert.NotNull(await servico.ObterAsync(marcaId));
    }

    [Fact]
    public async Task ExcluirMarcaSemProdutosSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoMarcas>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");

        var resultado = await servico.ExcluirAsync(marcaId);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Null(await servico.ObterAsync(marcaId));
    }
}