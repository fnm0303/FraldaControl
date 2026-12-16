using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class TamanhoRepositorio : ITamanhoRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public TamanhoRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IReadOnlyList<TamanhoDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Tamanhos.AsNoTracking();

        if (ativo is not null)
        {
            consulta = consulta.Where(tamanho => tamanho.Ativo == ativo.Value);
        }

        return await consulta
            .OrderBy(tamanho => tamanho.Ordem)
            .ThenBy(tamanho => tamanho.Descricao)
            .Select(tamanho => new TamanhoDto(tamanho.Id, tamanho.Descricao, tamanho.Ordem, tamanho.Ativo))
            .ToListAsync(cancellationToken);
    }

    public Task<Tamanho?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _banco.Tamanhos.FirstOrDefaultAsync(tamanho => tamanho.Id == id, cancellationToken);
    }

    public Task<bool> ExisteDescricaoAsync(
        string descricao,
        Guid? ignorarId = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Tamanhos.Where(tamanho => tamanho.Descricao == descricao);

        if (ignorarId is not null)
        {
            consulta = consulta.Where(tamanho => tamanho.Id != ignorarId.Value);
        }

        return consulta.AnyAsync(cancellationToken);
    }

    public Task<bool> ExisteOrdemAsync(int ordem, Guid? ignorarId = null, CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Tamanhos.Where(tamanho => tamanho.Ordem == ordem);

        if (ignorarId is not null)
        {
            consulta = consulta.Where(tamanho => tamanho.Id != ignorarId.Value);
        }

        return consulta.AnyAsync(cancellationToken);
    }

    public Task<bool> PossuiProdutosAsync(Guid tamanhoId, CancellationToken cancellationToken = default)
    {
        return _banco.Produtos.AnyAsync(produto => produto.TamanhoId == tamanhoId, cancellationToken);
    }

    public void Adicionar(Tamanho tamanho)
    {
        _banco.Tamanhos.Add(tamanho);
    }

    public void Remover(Tamanho tamanho)
    {
        _banco.Tamanhos.Remove(tamanho);
    }
}