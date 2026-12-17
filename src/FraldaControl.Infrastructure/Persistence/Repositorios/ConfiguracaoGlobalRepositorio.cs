using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class ConfiguracaoGlobalRepositorio : IConfiguracaoGlobalRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public ConfiguracaoGlobalRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public Task<ConfiguracaoGlobal?> ObterAsync(CancellationToken cancellationToken = default)
    {
        return _banco.ConfiguracoesGlobais
            .AsNoTracking()
            .FirstOrDefaultAsync(configuracao => configuracao.Id == ConfiguracaoGlobal.IdFixo, cancellationToken);
    }

    public Task<ConfiguracaoGlobal?> ObterParaEdicaoAsync(CancellationToken cancellationToken = default)
    {
        return _banco.ConfiguracoesGlobais
            .FirstOrDefaultAsync(configuracao => configuracao.Id == ConfiguracaoGlobal.IdFixo, cancellationToken);
    }

    public void Adicionar(ConfiguracaoGlobal configuracao)
    {
        _banco.ConfiguracoesGlobais.Add(configuracao);
    }
}