using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Enums;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.IntegrationTests.Estoque;

public class ConcorrenciaTests
{
    [Fact]
    public async Task DuasSaidasSimultaneasNaoDeixamSaldoNegativo()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out var usuarioAtual);
        usuarioAtual.UsuarioId = await EstoqueHelper.ObterAdminIdAsync(fabrica);

        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        await EstoqueHelper.CriarMovimentacaoAsync(
            fabrica,
            produtoId,
            TipoMovimentacao.Entrada,
            quantidade: 1);

        var dados = new DadosMovimentacao(
            produtoId,
            TipoMovimentacao.Saida,
            EmbalagemMovimentacao.Unidade,
            20,
            DateTimeOffset.UtcNow,
            null,
            "Consumo simultâneo");

        using var escopo1 = fabrica.Services.CreateScope();
        using var escopo2 = fabrica.Services.CreateScope();
        var servico1 = escopo1.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();
        var servico2 = escopo2.ServiceProvider.GetRequiredService<ServicoMovimentacoes>();

        var tarefa1 = servico1.CriarAsync(dados);
        var tarefa2 = servico2.CriarAsync(dados);
        var resultados = await Task.WhenAll(tarefa1, tarefa2);

        Assert.Equal(1, resultados.Count(resultado => resultado.Sucesso));
        Assert.Equal(
            1,
            resultados.Count(resultado => !resultado.Sucesso && resultado.Codigo == CodigosErro.EstoqueInsuficiente));
        Assert.Equal(10, await EstoqueHelper.ObterSaldoAsync(fabrica, produtoId));
    }

    [Fact]
    public async Task ConexoesAplicamBusyTimeoutDe5000()
    {
        using var fabrica = EstoqueHelper.CriarFabrica(out _);
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        await banco.Database.OpenConnectionAsync();
        var conexao = banco.Database.GetDbConnection();
        using var comando = conexao.CreateCommand();
        comando.CommandText = "PRAGMA busy_timeout;";
        var valor = (long)(await comando.ExecuteScalarAsync())!;

        Assert.Equal(5000L, valor);
    }
}