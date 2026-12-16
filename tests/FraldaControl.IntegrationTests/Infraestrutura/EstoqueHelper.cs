using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FraldaControl.IntegrationTests.Infraestrutura;

internal static class EstoqueHelper
{
    public static FabricaAplicacao CriarFabrica(out UsuarioAtualTeste usuarioAtual)
    {
        var fake = new UsuarioAtualTeste();

        var fabrica = new FabricaAplicacao(servicos =>
        {
            servicos.RemoveAll<ICurrentUserService>();
            servicos.AddSingleton<ICurrentUserService>(fake);
        });

        usuarioAtual = fake;
        return fabrica;
    }

    public static async Task<Guid> ObterAdminIdAsync(FabricaAplicacao fabrica)
    {
        using var escopo = fabrica.Services.CreateScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await gerenciador.FindByEmailAsync(FabricaAplicacao.EmailAdmin);

        Assert.NotNull(admin);
        return admin.Id;
    }

    public static async Task<Guid> CriarUsuarioAsync(
        FabricaAplicacao fabrica,
        string email,
        string nome = "Usuário de Teste")
    {
        using var escopo = fabrica.Services.CreateScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var usuario = new ApplicationUser(nome, email, TimeProvider.System.GetUtcNow());

        var criacao = await gerenciador.CreateAsync(usuario, HttpTestes.SenhaPadrao);
        Assert.True(criacao.Succeeded, string.Join(" ", criacao.Errors.Select(erro => erro.Description)));

        return usuario.Id;
    }

    public static async Task<Guid> CriarProdutoAsync(
        FabricaAplicacao fabrica,
        string marca = "Pampers",
        string tamanho = "M",
        string descricao = "Premium Care",
        int unidadesPorPacote = 30)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servicos = escopo.ServiceProvider;
        var servicoMarcas = servicos.GetRequiredService<ServicoMarcas>();
        var marcaExistente = (await servicoMarcas.ListarAsync())
            .FirstOrDefault(item => item.Nome.Equals(marca, StringComparison.OrdinalIgnoreCase));
        var marcaId = marcaExistente?.Id ?? await CadastrosHelper.CriarMarcaAsync(servicos, marca);
        var tamanhoId = await CadastrosHelper.ObterTamanhoPadraoAsync(servicos, tamanho);

        return await CadastrosHelper.CriarProdutoAsync(
            servicos,
            marcaId,
            tamanhoId,
            descricao,
            unidadesPorPacote);
    }

    public static async Task<Result<Guid>> TentarCriarMovimentacaoAsync(
        FabricaAplicacao fabrica,
        Guid produtoId,
        TipoMovimentacao tipo,
        int quantidade,
        EmbalagemMovimentacao embalagem = EmbalagemMovimentacao.Pacote,
        DateTimeOffset? dataHora = null,
        decimal? valorReais = null,
        string? motivo = null)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

        return await servico.CriarAsync(new DadosMovimentacao(
            produtoId,
            tipo,
            embalagem,
            quantidade,
            dataHora ?? DateTimeOffset.UtcNow,
            valorReais,
            motivo));
    }

    public static async Task<Guid> CriarMovimentacaoAsync(
        FabricaAplicacao fabrica,
        Guid produtoId,
        TipoMovimentacao tipo,
        int quantidade,
        EmbalagemMovimentacao embalagem = EmbalagemMovimentacao.Pacote,
        DateTimeOffset? dataHora = null,
        decimal? valorReais = null,
        string? motivo = null)
    {
        var resultado = await TentarCriarMovimentacaoAsync(
            fabrica,
            produtoId,
            tipo,
            quantidade,
            embalagem,
            dataHora,
            valorReais,
            motivo);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        return resultado.Valor;
    }

    public static async Task<ProdutoEstoqueDto> ObterProdutoEstoqueAsync(
        FabricaAplicacao fabrica,
        Guid produtoId)
    {
        using var escopo = fabrica.Services.CreateScope();
        var servico = escopo.ServiceProvider.GetRequiredService<ServicoConsultaEstoque>();
        var produto = await servico.ObterProdutoAsync(produtoId);

        Assert.NotNull(produto);
        return produto;
    }

    public static async Task<int> ObterSaldoAsync(FabricaAplicacao fabrica, Guid produtoId)
    {
        return (await ObterProdutoEstoqueAsync(fabrica, produtoId)).SaldoUnidades;
    }
}