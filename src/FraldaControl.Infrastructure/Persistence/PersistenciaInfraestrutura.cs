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
        servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();

        servicos.AddScoped<ServicoMarcas>();
        servicos.AddScoped<ServicoTamanhos>();
        servicos.AddScoped<ServicoProdutos>();

        return servicos;
    }
}