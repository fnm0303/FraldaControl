using FraldaControl.Application.Servicos;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Infraestrutura;

internal static class CadastrosHelper
{
    public static async Task<Guid> CriarMarcaAsync(IServiceProvider servicos, string nome)
    {
        var resultado = await servicos.GetRequiredService<ServicoMarcas>().CriarAsync(nome);
        Assert.True(resultado.Sucesso, resultado.Mensagem);
        return resultado.Valor;
    }

    public static async Task<Guid> CriarTamanhoAsync(IServiceProvider servicos, string descricao, int ordem)
    {
        var resultado = await servicos.GetRequiredService<ServicoTamanhos>().CriarAsync(descricao, ordem);
        Assert.True(resultado.Sucesso, resultado.Mensagem);
        return resultado.Valor;
    }

    public static async Task<Guid> CriarProdutoAsync(
        IServiceProvider servicos,
        Guid marcaId,
        Guid tamanhoId,
        string descricao = "Premium Care",
        int unidadesPorPacote = 30)
    {
        var resultado = await servicos.GetRequiredService<ServicoProdutos>()
            .CriarAsync(marcaId, tamanhoId, descricao, unidadesPorPacote);
        Assert.True(resultado.Sucesso, resultado.Mensagem);
        return resultado.Valor;
    }

    public static async Task<Guid> ObterTamanhoPadraoAsync(IServiceProvider servicos, string descricao = "M")
    {
        var tamanhos = await servicos.GetRequiredService<ServicoTamanhos>().ListarAsync();
        return tamanhos.Single(tamanho => tamanho.Descricao == descricao).Id;
    }
}