using FraldaControl.Application.Common;
using FraldaControl.Application.Servicos;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Cadastros;

public class TamanhoTests
{
    [Fact]
    public async Task CriarTamanhoComDescricaoDuplicadaSemDiferenciarMaiusculasFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoTamanhos>();

        var resultado = await servico.CriarAsync(" m ", 99);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.DescricaoDuplicada, resultado.Codigo);
    }

    [Fact]
    public async Task CriarTamanhoComOrdemDuplicadaFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoTamanhos>();

        var resultado = await servico.CriarAsync("Especial", 3);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.OrdemDuplicada, resultado.Codigo);
    }

    [Fact]
    public async Task AtualizarTamanhoMantendoPropriaDescricaoEmOutraCaixaSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoTamanhos>();
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "RN");

        var resultado = await servico.AtualizarAsync(tamanhoId, "rn", 1);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        var tamanho = await servico.ObterAsync(tamanhoId);
        Assert.NotNull(tamanho);
        Assert.Equal("rn", tamanho.Descricao);
    }

    [Fact]
    public async Task ExcluirTamanhoComProdutosVinculadosFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoTamanhos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId);

        var resultado = await servico.ExcluirAsync(tamanhoId);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.TamanhoEmUso, resultado.Codigo);
        Assert.NotNull(await servico.ObterAsync(tamanhoId));
    }

    [Fact]
    public async Task ExcluirTamanhoSemProdutosSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoTamanhos>();

        var tamanhoId = await CadastrosHelper.CriarTamanhoAsync(servicos, "Especial", 99);

        var resultado = await servico.ExcluirAsync(tamanhoId);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Null(await servico.ObterAsync(tamanhoId));
    }
}