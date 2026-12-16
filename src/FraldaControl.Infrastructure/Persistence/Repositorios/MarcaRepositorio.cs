using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class MarcaRepositorio : IMarcaRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public MarcaRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IReadOnlyList<MarcaDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Marcas.AsNoTracking();

        if (ativo is not null)
        {
            consulta = consulta.Where(marca => marca.Ativo == ativo.Value);
        }

        return await consulta
            .OrderBy(marca => marca.Nome)
            .Select(marca => new MarcaDto(marca.Id, marca.Nome, marca.Ativo))
            .ToListAsync(cancellationToken);
    }

    public Task<Marca?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _banco.Marcas.FirstOrDefaultAsync(marca => marca.Id == id, cancellationToken);
    }

    public Task<bool> ExisteNomeAsync(string nome, Guid? ignorarId = null, CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Marcas.Where(marca => marca.Nome == nome);

        if (ignorarId is not null)
        {
            consulta = consulta.Where(marca => marca.Id != ignorarId.Value);
        }

        return consulta.AnyAsync(cancellationToken);
    }

    public Task<bool> PossuiProdutosAsync(Guid marcaId, CancellationToken cancellationToken = default)
    {
        return _banco.Produtos.AnyAsync(produto => produto.MarcaId == marcaId, cancellationToken);
    }

    public void Adicionar(Marca marca)
    {
        _banco.Marcas.Add(marca);
    }

    public void Remover(Marca marca)
    {
        _banco.Marcas.Remove(marca);
    }
}