using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class ConfiguracaoEstoqueRepositorio : IConfiguracaoEstoqueRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public ConfiguracaoEstoqueRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public Task<ConfiguracaoEstoque?> ObterAsync(Guid produtoId, CancellationToken cancellationToken = default)
    {
        return _banco.ConfiguracoesEstoque.FirstOrDefaultAsync(
            configuracao => configuracao.ProdutoId == produtoId,
            cancellationToken);
    }

    public Task<bool> ExisteParaProdutoAsync(Guid produtoId, CancellationToken cancellationToken = default)
    {
        return _banco.ConfiguracoesEstoque.AnyAsync(
            configuracao => configuracao.ProdutoId == produtoId,
            cancellationToken);
    }

    public void Adicionar(ConfiguracaoEstoque configuracao)
    {
        _banco.ConfiguracoesEstoque.Add(configuracao);
    }

    public void Remover(ConfiguracaoEstoque configuracao)
    {
        _banco.ConfiguracoesEstoque.Remove(configuracao);
    }
}