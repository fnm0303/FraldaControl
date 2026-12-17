using FraldaControl.Application.Common;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Configuracao;

public class ConfiguracaoTests
{
    [Fact]
    public async Task ProdutoSemConfiguracaoUsaPadroesGlobais()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var configuracao = await servico.ObterProdutoAsync(produtoId);

        Assert.NotNull(configuracao);
        Assert.False(configuracao.PossuiConfiguracao);
        Assert.Equal(20, configuracao.EstoqueMinimoEfetivo);
        Assert.Equal(50, configuracao.EstoqueIdealEfetivo);
        Assert.Null(configuracao.EstoqueMinimoProprio);
        Assert.Null(configuracao.EstoqueIdealProprio);
        Assert.True(configuracao.Ativo);
    }

    [Fact]
    public async Task ConfiguracaoDoProdutoSobrescrevePadroesENaoEhAfetadaPelaMudancaGlobal()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoGlobalId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Padrão global");
        var produtoProprioId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Config própria");

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoProprioId, 5, 15)).Sucesso);
            Assert.True((await servico.AtualizarGlobalAsync(10, 30)).Sucesso);
        }

        using var escopoConsulta = fabrica.Services.CreateScope();
        var configuracaoServico = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var consulta = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();

        var produtoGlobal = await consulta.ObterProdutoAsync(produtoGlobalId);
        var produtoProprio = await consulta.ObterProdutoAsync(produtoProprioId);
        var global = await configuracaoServico.ObterGlobalAsync();

        Assert.NotNull(produtoGlobal);
        Assert.Equal(10, produtoGlobal.EstoqueMinimo);
        Assert.Equal(30, produtoGlobal.EstoqueIdeal);
        Assert.False(produtoGlobal.PossuiConfiguracao);

        Assert.NotNull(produtoProprio);
        Assert.Equal(5, produtoProprio.EstoqueMinimo);
        Assert.Equal(15, produtoProprio.EstoqueIdeal);
        Assert.True(produtoProprio.PossuiConfiguracao);

        Assert.Equal(10, global.EstoqueMinimoPadrao);
        Assert.Equal(30, global.EstoqueIdealPadrao);
    }

    [Fact]
    public async Task ConfiguracaoInvalidaRetornaDadosInvalidosENaoPersiste()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();

        var minimoNegativo = await servico.DefinirProdutoAsync(produtoId, -1, 30);
        var idealMenor = await servico.DefinirProdutoAsync(produtoId, 30, 29);

        Assert.False(minimoNegativo.Sucesso);
        Assert.Equal(CodigosErro.DadosInvalidos, minimoNegativo.Codigo);
        Assert.False(idealMenor.Sucesso);
        Assert.Equal(CodigosErro.DadosInvalidos, idealMenor.Codigo);

        var configuracao = await servico.ObterProdutoAsync(produtoId);
        Assert.NotNull(configuracao);
        Assert.False(configuracao.PossuiConfiguracao);
    }

    [Fact]
    public async Task AtualizarConfiguracaoComValoresInvalidosPreservaValoresAnteriores()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        Assert.True((await servico.DefinirProdutoAsync(produtoId, 10, 30)).Sucesso);

        var minimoNegativo = await servico.DefinirProdutoAsync(produtoId, -1, 30);
        var idealMenor = await servico.DefinirProdutoAsync(produtoId, 40, 39);

        Assert.Equal(CodigosErro.DadosInvalidos, minimoNegativo.Codigo);
        Assert.Equal(CodigosErro.DadosInvalidos, idealMenor.Codigo);

        var configuracao = await servico.ObterProdutoAsync(produtoId);
        Assert.NotNull(configuracao);
        Assert.True(configuracao.PossuiConfiguracao);
        Assert.Equal(10, configuracao.EstoqueMinimoEfetivo);
        Assert.Equal(30, configuracao.EstoqueIdealEfetivo);
    }

    [Fact]
    public async Task DefinirConfiguracaoDuasVezesAtualizaExistente()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 5, 15)).Sucesso);
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 8, 20)).Sucesso);
        }

        using var escopoVerificacao = fabrica.Services.CreateScope();
        var banco = escopoVerificacao.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
        var configuracao = await banco.ConfiguracoesEstoque.SingleAsync(item => item.ProdutoId == produtoId);

        Assert.Equal(8, configuracao.EstoqueMinimo);
        Assert.Equal(20, configuracao.EstoqueIdeal);
        Assert.NotEqual(default, configuracao.AtualizadoEm);
    }

    [Fact]
    public async Task RemoverConfiguracaoVoltaAoPadraoGlobal()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.AtualizarGlobalAsync(10, 30)).Sucesso);
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 5, 15)).Sucesso);
            Assert.True((await servico.RemoverProdutoAsync(produtoId)).Sucesso);
            Assert.True((await servico.RemoverProdutoAsync(produtoId)).Sucesso);
        }

        using var escopoVerificacao = fabrica.Services.CreateScope();
        var servicoVerificacao = escopoVerificacao.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var banco = escopoVerificacao.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
        var configuracao = await servicoVerificacao.ObterProdutoAsync(produtoId);

        Assert.NotNull(configuracao);
        Assert.False(configuracao.PossuiConfiguracao);
        Assert.Equal(10, configuracao.EstoqueMinimoEfetivo);
        Assert.Equal(30, configuracao.EstoqueIdealEfetivo);
        Assert.Null(configuracao.EstoqueMinimoProprio);
        Assert.Null(configuracao.EstoqueIdealProprio);
        Assert.False(await banco.ConfiguracoesEstoque.AnyAsync(item => item.ProdutoId == produtoId));
    }

    [Fact]
    public async Task ListarProdutosComConfiguracaoRetornaValoresEfetivosEOrigem()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoPadraoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Padrão");
        var produtoProprioId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Próprio");

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoProprioId, 7, 21)).Sucesso);
        }

        using var escopoConsulta = fabrica.Services.CreateScope();
        var servicoConsulta = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var produtos = await servicoConsulta.ListarProdutosAsync();

        var padrao = produtos.Single(item => item.ProdutoId == produtoPadraoId);
        var proprio = produtos.Single(item => item.ProdutoId == produtoProprioId);

        Assert.False(padrao.PossuiConfiguracao);
        Assert.Equal(20, padrao.EstoqueMinimoEfetivo);
        Assert.Equal(50, padrao.EstoqueIdealEfetivo);
        Assert.Null(padrao.EstoqueMinimoProprio);
        Assert.Null(padrao.EstoqueIdealProprio);

        Assert.True(proprio.PossuiConfiguracao);
        Assert.Equal(7, proprio.EstoqueMinimoEfetivo);
        Assert.Equal(21, proprio.EstoqueIdealEfetivo);
        Assert.Equal(7, proprio.EstoqueMinimoProprio);
        Assert.Equal(21, proprio.EstoqueIdealProprio);
    }

    [Fact]
    public async Task ConfiguracaoDeProdutoInexistenteRetornaProdutoNaoEncontrado()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
        var inexistente = Guid.NewGuid();

        var resultado = await servico.DefinirProdutoAsync(inexistente, 5, 15);
        var configuracao = await servico.ObterProdutoAsync(inexistente);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.ProdutoNaoEncontrado, resultado.Codigo);
        Assert.Null(configuracao);
    }

    [Fact]
    public async Task ProdutoComConfiguracaoNaoPodeSerExcluidoAteRemoverConfiguracao()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoConfiguracoes = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servicoConfiguracoes.DefinirProdutoAsync(produtoId, 5, 15)).Sucesso);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            var bloqueada = await servicoProdutos.ExcluirAsync(produtoId);

            Assert.False(bloqueada.Sucesso);
            Assert.Equal(CodigosErro.ProdutoEmUso, bloqueada.Codigo);
            Assert.NotNull(await servicoProdutos.ObterAsync(produtoId));
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoConfiguracoes = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servicoConfiguracoes.RemoverProdutoAsync(produtoId)).Sucesso);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicoProdutos = escopo.ServiceProvider.GetRequiredService<ServicoProdutos>();
            var exclusao = await servicoProdutos.ExcluirAsync(produtoId);

            Assert.True(exclusao.Sucesso, exclusao.Mensagem);
            Assert.Null(await servicoProdutos.ObterAsync(produtoId));
        }
    }

    [Fact]
    public async Task SituacaoDoProdutoUsaConfiguracaoPropria()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 15,
            embalagem: EmbalagemMovimentacao.Unidade);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 10, 30)).Sucesso);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var consulta = escopo.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
            var produto = await consulta.ObterProdutoAsync(produtoId);

            Assert.NotNull(produto);
            Assert.Equal(15, produto.SaldoUnidades);
            Assert.Equal(10, produto.EstoqueMinimo);
            Assert.Equal(30, produto.EstoqueIdeal);
            Assert.True(produto.PossuiConfiguracao);
            Assert.Equal(SituacaoEstoque.Atencao, produto.Situacao);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(produtoId, 15, 15)).Sucesso);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var consulta = escopo.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
            var produto = await consulta.ObterProdutoAsync(produtoId);

            Assert.NotNull(produto);
            Assert.Equal(SituacaoEstoque.Critico, produto.Situacao);
        }
    }

    [Fact]
    public async Task DashboardAplicaConfiguracaoPorProdutoNosAlertas()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var comConfiguracaoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Com configuração");
        var padraoId = await EstoqueHelper.CriarProdutoAsync(fabrica, descricao: "Padrão global");

        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            comConfiguracaoId,
            TipoMovimentacao.Entrada,
            15,
            EmbalagemMovimentacao.Unidade);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            padraoId,
            TipoMovimentacao.Entrada,
            20,
            EmbalagemMovimentacao.Unidade);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            Assert.True((await servico.DefinirProdutoAsync(comConfiguracaoId, 5, 10)).Sucesso);
        }

        using var escopoConsulta = fabrica.Services.CreateScope();
        var consulta = escopoConsulta.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
        var dashboard = await consulta.ObterDashboardAsync();

        Assert.Equal(35L, dashboard.TotalUnidadesEmEstoque);
        Assert.Equal(1, dashboard.ProdutosCriticos);
        Assert.Equal(0, dashboard.ProdutosAtencao);
        Assert.Equal([padraoId], dashboard.PrecisaRepor.Select(item => item.ProdutoId));
    }

    [Fact]
    public async Task AtualizarPadroesGlobaisComValoresInvalidosPreservaAnteriores()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();

        var minimoNegativo = await servico.AtualizarGlobalAsync(-1, 50);
        var idealMenor = await servico.AtualizarGlobalAsync(30, 29);
        var global = await servico.ObterGlobalAsync();

        Assert.False(minimoNegativo.Sucesso);
        Assert.Equal(CodigosErro.DadosInvalidos, minimoNegativo.Codigo);
        Assert.False(idealMenor.Sucesso);
        Assert.Equal(CodigosErro.DadosInvalidos, idealMenor.Codigo);
        Assert.Equal(20, global.EstoqueMinimoPadrao);
        Assert.Equal(50, global.EstoqueIdealPadrao);
    }

    [Fact]
    public async Task AtualizarPadroesGlobaisCriaLinhaQuandoAusente()
    {
        using var fabrica = new FabricaAplicacao();

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            var existente = await banco.ConfiguracoesGlobais.SingleAsync();
            banco.ConfiguracoesGlobais.Remove(existente);
            await banco.SaveChangesAsync();
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            var padrao = await servico.ObterGlobalAsync();

            Assert.Equal(20, padrao.EstoqueMinimoPadrao);
            Assert.Equal(50, padrao.EstoqueIdealPadrao);

            var atualizacao = await servico.AtualizarGlobalAsync(12, 24);
            Assert.True(atualizacao.Sucesso, atualizacao.Mensagem);
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoConfiguracoes>();
            var global = await servico.ObterGlobalAsync();

            Assert.Equal(12, global.EstoqueMinimoPadrao);
            Assert.Equal(24, global.EstoqueIdealPadrao);
        }
    }
}