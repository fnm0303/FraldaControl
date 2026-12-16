using FraldaControl.Application.Common;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.Infrastructure.Persistence.Seed;
using FraldaControl.IntegrationTests.Infraestrutura;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FraldaControl.IntegrationTests.Cadastros;

public class SeedTests
{
    [Fact]
    public async Task SeedCriaOsCincoTamanhosPadrao()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        var descricoes = await banco.Tamanhos
            .OrderBy(tamanho => tamanho.Ordem)
            .Select(tamanho => tamanho.Descricao)
            .ToListAsync();

        Assert.Equal(["RN", "P", "M", "G", "XG"], descricoes);
    }

    [Fact]
    public async Task SeedExecutadoNovamenteNaoDuplicaDados()
    {
        using var fabrica = new FabricaAplicacao();

        await ExecutarSeedAsync(fabrica);
        await ExecutarSeedAsync(fabrica);

        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        Assert.Equal(5, await banco.Tamanhos.CountAsync());
        Assert.Equal(2, await banco.Roles.CountAsync());
        Assert.Equal(1, await banco.Users.CountAsync());
        Assert.Equal(1, await banco.ConfiguracoesGlobais.CountAsync());
    }

    [Fact]
    public async Task SeedCriaConfiguracaoGlobalComPadroes20E50EmUtc()
    {
        using var fabrica = new FabricaAplicacao();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();

        var configuracao = await banco.ConfiguracoesGlobais.SingleAsync();

        Assert.Equal(ConfiguracaoGlobal.IdFixo, configuracao.Id);
        Assert.Equal(20, configuracao.EstoqueMinimoPadrao);
        Assert.Equal(50, configuracao.EstoqueIdealPadrao);
        Assert.NotEqual(default, configuracao.AtualizadoEm);
        Assert.Equal(TimeSpan.Zero, configuracao.AtualizadoEm.Offset);
    }

    [Fact]
    public async Task SeedNaoSobrescreveConfiguracaoEACriaNovamenteMesmoComAdminExistente()
    {
        using var fabrica = new FabricaAplicacao();

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            var configuracao = await banco.ConfiguracoesGlobais.SingleAsync();
            configuracao.AtualizarLimites(15, 45);
            await banco.SaveChangesAsync();
        }

        await ExecutarSeedAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            var configuracao = await banco.ConfiguracoesGlobais.SingleAsync();
            Assert.Equal(15, configuracao.EstoqueMinimoPadrao);
            Assert.Equal(45, configuracao.EstoqueIdealPadrao);
            Assert.Equal(1, await banco.ConfiguracoesGlobais.CountAsync());
        }

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            banco.ConfiguracoesGlobais.RemoveRange(banco.ConfiguracoesGlobais);
            await banco.SaveChangesAsync();
        }

        await ExecutarSeedAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            var configuracao = await banco.ConfiguracoesGlobais.SingleAsync();
            Assert.Equal(20, configuracao.EstoqueMinimoPadrao);
            Assert.Equal(50, configuracao.EstoqueIdealPadrao);
            Assert.Equal(1, await banco.Users.CountAsync());
        }
    }

    [Fact]
    public async Task SeedPulaTamanhoPadraoQuandoOrdemEstaOcupada()
    {
        using var fabrica = new FabricaAplicacao();

        using (var escopo = fabrica.Services.CreateScope())
        {
            var servicos = escopo.ServiceProvider;
            var tamanho = await servicos.GetRequiredService<ServicoTamanhos>()
                .CriarAsync("Especial", 2);

            // A ordem 2 é do tamanho padrão P; libera a descrição P excluindo-o
            // e cria outro registro na ordem 2 antes de repetir o seed.
            Assert.False(tamanho.Sucesso);
            Assert.Equal(CodigosErro.OrdemDuplicada, tamanho.Codigo);

            var servico = servicos.GetRequiredService<ServicoTamanhos>();
            var p = (await servico.ListarAsync()).Single(item => item.Descricao == "P");
            Assert.True((await servico.ExcluirAsync(p.Id)).Sucesso);
            Assert.True((await servico.CriarAsync("Especial", 2)).Sucesso);
        }

        await ExecutarSeedAsync(fabrica);

        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<FraldaControlDbContext>();
            var descricoes = await banco.Tamanhos
                .OrderBy(tamanho => tamanho.Ordem)
                .Select(tamanho => tamanho.Descricao)
                .ToListAsync();

            Assert.Equal(["RN", "Especial", "M", "G", "XG"], descricoes);
        }
    }

    private static async Task ExecutarSeedAsync(FabricaAplicacao fabrica)
    {
        var servicos = fabrica.Services;

        await SemeadorInicial.SemearAsync(
            servicos,
            servicos.GetRequiredService<IConfiguration>(),
            servicos.GetRequiredService<TimeProvider>(),
            servicos.GetRequiredService<ILoggerFactory>().CreateLogger("Testes.Seed"));
    }
}