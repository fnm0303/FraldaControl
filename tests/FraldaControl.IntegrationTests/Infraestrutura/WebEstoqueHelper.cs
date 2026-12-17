using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;
using FraldaControl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Infraestrutura;

/// <summary>
/// Semeadura direta de movimentações para testes Web. A criação pela UI é
/// exercitada nos próprios testes; aqui o objetivo é montar cenários de leitura
/// com um usuário responsável válido.
/// </summary>
internal static class WebEstoqueHelper
{
    public static async Task<Guid> CriarMovimentacaoAsync(
        FabricaAplicacao fabrica,
        Guid produtoId,
        TipoMovimentacao tipo,
        int quantidade,
        EmbalagemMovimentacao embalagem = EmbalagemMovimentacao.Pacote,
        DateTimeOffset? dataHora = null,
        decimal? valorReais = null,
        string? motivo = null,
        Guid? usuarioId = null)
    {
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
        var produto = await banco.Produtos.SingleAsync(item => item.Id == produtoId);
        var responsavel = usuarioId ?? await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var agora = DateTimeOffset.UtcNow;
        var valorCentavos = valorReais is null
            ? (long?)null
            : (long)Math.Round(valorReais.Value * 100m, MidpointRounding.AwayFromZero);

        var movimentacao = new MovimentacaoEstoque(
            produtoId,
            tipo,
            embalagem,
            quantidade,
            produto.UnidadesPorPacote,
            dataHora ?? agora.AddMinutes(-1),
            valorCentavos,
            motivo,
            responsavel,
            agora);

        banco.MovimentacoesEstoque.Add(movimentacao);
        await banco.SaveChangesAsync();

        return movimentacao.Id;
    }

    public static async Task CriarMovimentacoesAsync(
        FabricaAplicacao fabrica,
        Guid produtoId,
        int quantidade,
        DateTimeOffset inicio)
    {
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
        var produto = await banco.Produtos.SingleAsync(item => item.Id == produtoId);
        var responsavel = await EstoqueHelper.ObterAdminIdAsync(fabrica);
        var agora = DateTimeOffset.UtcNow;

        for (var indice = 0; indice < quantidade; indice++)
        {
            banco.MovimentacoesEstoque.Add(new MovimentacaoEstoque(
                produtoId,
                TipoMovimentacao.Entrada,
                EmbalagemMovimentacao.Unidade,
                1,
                produto.UnidadesPorPacote,
                inicio.AddMinutes(indice),
                null,
                null,
                responsavel,
                agora));
        }

        await banco.SaveChangesAsync();
    }
}