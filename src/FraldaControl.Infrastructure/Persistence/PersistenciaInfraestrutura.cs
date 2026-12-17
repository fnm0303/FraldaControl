using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Servicos;
using FraldaControl.Infrastructure.Persistence.Repositorios;

using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.Infrastructure.Persistence;

public static class PersistenciaInfraestrutura
{
    public static IServiceCollection AdicionarPersistenciaFraldaControl(this IServiceCollection servicos)
    {
        servicos.AddScoped<IMarcaRepositorio, MarcaRepositorio>();
        servicos.AddScoped<ITamanhoRepositorio, TamanhoRepositorio>();
        servicos.AddScoped<IProdutoRepositorio, ProdutoRepositorio>();
        servicos.AddScoped<IMovimentacaoRepositorio, MovimentacaoRepositorio>();
        servicos.AddScoped<IConfiguracaoGlobalRepositorio, ConfiguracaoGlobalRepositorio>();
        servicos.AddScoped<IConfiguracaoEstoqueRepositorio, ConfiguracaoEstoqueRepositorio>();
        servicos.AddScoped<IConsultaEstoqueRepositorio, ConsultaEstoqueRepositorio>();
        servicos.AddScoped<IUsuarioConsultaRepositorio, UsuarioConsultaRepositorio>();
        servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();

        servicos.AddSingleton(new SemaphoreSlim(1, 1));
        servicos.AddScoped<IExecutorEscritaEstoque, ExecutorEscritaEstoque>();

        servicos.AddScoped<ServicoMarcas>();
        servicos.AddScoped<ServicoTamanhos>();
        servicos.AddScoped<ServicoProdutos>();
        servicos.AddScoped<ServicoMovimentacoes>();
        servicos.AddScoped<ServicoConsultaEstoque>();
        servicos.AddScoped<ServicoConfiguracoes>();

        return servicos;
    }
}