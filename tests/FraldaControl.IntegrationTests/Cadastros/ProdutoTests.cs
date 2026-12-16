using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Cadastros;

public class ProdutoTests
{
    [Fact]
    public async Task ListarProdutosProjetaNomesEOrdena()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var pampersId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var huggiesId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");
        var tamanhoM = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
        var tamanhoG = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "G");

        var premiumId = await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoM, "Premium Care", 30);
        await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoG, "Confort", 24);
        await CadastrosHelper.CriarProdutoAsync(servicos, huggiesId, tamanhoM, "Supreme", 40);

        var produtos = await servico.ListarAsync();

        Assert.Equal(["Supreme", "Premium Care", "Confort"], produtos.Select(produto => produto.Descricao));

        var premium = produtos.Single(produto => produto.Id == premiumId);
        Assert.Equal("Pampers", premium.MarcaNome);
        Assert.Equal("M", premium.TamanhoDescricao);
        Assert.Equal(30, premium.UnidadesPorPacote);
        Assert.True(premium.Ativo);
    }

    [Fact]
    public async Task ListarProdutosFiltraPorMarcaTamanhoEAtivo()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var pampersId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var huggiesId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");
        var tamanhoM = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
        var tamanhoG = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "G");

        var premiumId = await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoM, "Premium Care");
        await CadastrosHelper.CriarProdutoAsync(servicos, pampersId, tamanhoG, "Confort");
        await CadastrosHelper.CriarProdutoAsync(servicos, huggiesId, tamanhoM, "Supreme");
        Assert.True((await servico.DesativarAsync(premiumId)).Sucesso);

        Assert.Equal(2, (await servico.ListarAsync(new FiltroProdutos(MarcaId: pampersId))).Count);
        Assert.Equal(2, (await servico.ListarAsync(new FiltroProdutos(TamanhoId: tamanhoM))).Count);
        Assert.Equal(2, (await servico.ListarAsync(new FiltroProdutos(Ativo: true))).Count);

        var inativos = await servico.ListarAsync(new FiltroProdutos(Ativo: false));
        Assert.Equal(["Premium Care"], inativos.Select(produto => produto.Descricao));
    }

    [Fact]
    public async Task CriarProdutoDuplicadoSemDiferenciarMaiusculasFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoM = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "M");
        var tamanhoG = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, "G");
        await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoM, "Premium Care");

        var duplicado = await servico.CriarAsync(marcaId, tamanhoM, "  premium care  ", 30);
        var outroTamanho = await servico.CriarAsync(marcaId, tamanhoG, "Premium Care", 24);

        Assert.False(duplicado.Sucesso);
        Assert.Equal(CodigosErro.ProdutoDuplicado, duplicado.Codigo);
        Assert.True(outroTamanho.Sucesso, outroTamanho.Mensagem);
    }

    [Fact]
    public async Task CriarProdutoComMarcaInativaFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        Assert.True((await servicos.GetRequiredService<ServicoMarcas>().DesativarAsync(marcaId)).Sucesso);

        var resultado = await servicos.GetRequiredService<ServicoProdutos>()
            .CriarAsync(marcaId, tamanhoId, "Premium Care", 30);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.MarcaInativa, resultado.Codigo);
    }

    [Fact]
    public async Task CriarProdutoComTamanhoInativoFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        Assert.True((await servicos.GetRequiredService<ServicoTamanhos>().DesativarAsync(tamanhoId)).Sucesso);

        var resultado = await servicos.GetRequiredService<ServicoProdutos>()
            .CriarAsync(marcaId, tamanhoId, "Premium Care", 30);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.TamanhoInativo, resultado.Codigo);
    }

    [Fact]
    public async Task CriarProdutoComVinculoInexistenteFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);

        var marcaInexistente = await servico.CriarAsync(Guid.NewGuid(), tamanhoId, "Premium Care", 30);
        Assert.Equal(CodigosErro.MarcaNaoEncontrada, marcaInexistente.Codigo);

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoInexistente = await servico.CriarAsync(marcaId, Guid.NewGuid(), "Premium Care", 30);
        Assert.Equal(CodigosErro.TamanhoNaoEncontrado, tamanhoInexistente.Codigo);
    }

    [Fact]
    public async Task AtualizarProdutoMantendoVinculoInativoSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();
        var servicoMarcas = servicos.GetRequiredService<ServicoMarcas>();
        var servicoTamanhos = servicos.GetRequiredService<ServicoTamanhos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        var produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care", 30);
        Assert.True((await servicoMarcas.DesativarAsync(marcaId)).Sucesso);
        Assert.True((await servicoTamanhos.DesativarAsync(tamanhoId)).Sucesso);

        var mantendo = await servico.AtualizarAsync(produtoId, marcaId, tamanhoId, "Premium Care Plus", 32);
        Assert.True(mantendo.Sucesso, mantendo.Mensagem);

        var produto = await servico.ObterAsync(produtoId);
        Assert.NotNull(produto);
        Assert.Equal("Premium Care Plus", produto.Descricao);
        Assert.Equal(32, produto.UnidadesPorPacote);

        var outraMarcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Huggies");
        Assert.True((await servicoMarcas.DesativarAsync(outraMarcaId)).Sucesso);
        var trocandoMarca = await servico.AtualizarAsync(produtoId, outraMarcaId, tamanhoId, "Premium Care Plus", 32);
        Assert.Equal(CodigosErro.MarcaInativa, trocandoMarca.Codigo);

        var outroTamanhoId = await CadastrosHelper.CriarTamanhoAsync(servicos, "Especial", 99);
        Assert.True((await servicoTamanhos.DesativarAsync(outroTamanhoId)).Sucesso);
        var trocandoTamanho = await servico.AtualizarAsync(produtoId, marcaId, outroTamanhoId, "Premium Care Plus", 32);
        Assert.Equal(CodigosErro.TamanhoInativo, trocandoTamanho.Codigo);
    }

    [Fact]
    public async Task AtualizarProdutoParaCombinacaoDuplicadaFalha()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Premium Care");
        var confortId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId, "Confort");

        var duplicado = await servico.AtualizarAsync(confortId, marcaId, tamanhoId, "premium care", 24);
        Assert.False(duplicado.Sucesso);
        Assert.Equal(CodigosErro.ProdutoDuplicado, duplicado.Codigo);

        var proprioNome = await servico.AtualizarAsync(confortId, marcaId, tamanhoId, "CONFORT", 24);
        Assert.True(proprioNome.Sucesso, proprioNome.Mensagem);
    }

    [Fact]
    public async Task DesativarEReativarProdutoAlteraEstado()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        var produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId);

        Assert.True((await servico.DesativarAsync(produtoId)).Sucesso);
        var desativado = await servico.ObterAsync(produtoId);
        Assert.NotNull(desativado);
        Assert.False(desativado.Ativo);

        Assert.True((await servico.ReativarAsync(produtoId)).Sucesso);
        var reativado = await servico.ObterAsync(produtoId);
        Assert.NotNull(reativado);
        Assert.True(reativado.Ativo);
    }

    [Fact]
    public async Task ExcluirProdutoSemDependenciasSucede()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servico = servicos.GetRequiredService<ServicoProdutos>();

        var marcaId = await CadastrosHelper.CriarMarcaAsync(servicos, "Pampers");
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos);
        var produtoId = await CadastrosHelper.CriarProdutoAsync(servicos, marcaId, tamanhoId);

        var resultado = await servico.ExcluirAsync(produtoId);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Null(await servico.ObterAsync(produtoId));
        Assert.Empty(await servico.ListarAsync());
    }

    [Fact]
    public async Task OperacoesComProdutoInexistenteRetornamNaoEncontrado()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
        var inexistente = Guid.NewGuid();

        var atualizacao = await servico.AtualizarAsync(inexistente, Guid.NewGuid(), Guid.NewGuid(), "Produto", 30);
        var desativacao = await servico.DesativarAsync(inexistente);
        var reativacao = await servico.ReativarAsync(inexistente);
        var exclusao = await servico.ExcluirAsync(inexistente);

        Assert.Equal(CodigosErro.NaoEncontrado, atualizacao.Codigo);
        Assert.Equal(CodigosErro.NaoEncontrado, desativacao.Codigo);
        Assert.Equal(CodigosErro.NaoEncontrado, reativacao.Codigo);
        Assert.Equal(CodigosErro.NaoEncontrado, exclusao.Codigo);
        Assert.Null(await servico.ObterAsync(inexistente));
    }
}