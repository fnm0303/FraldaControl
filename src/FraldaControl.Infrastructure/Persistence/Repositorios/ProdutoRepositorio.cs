using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class ProdutoRepositorio : IProdutoRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public ProdutoRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IReadOnlyList<ProdutoDto>> ListarAsync(
        FiltroProdutos filtro,
        CancellationToken cancellationToken = default)
    {
        var consulta =
            from produto in _banco.Produtos.AsNoTracking()
            join marca in _banco.Marcas.AsNoTracking() on produto.MarcaId equals marca.Id
            join tamanho in _banco.Tamanhos.AsNoTracking() on produto.TamanhoId equals tamanho.Id
            select new
            {
                Produto = produto,
                MarcaNome = marca.Nome,
                TamanhoDescricao = tamanho.Descricao,
                TamanhoOrdem = tamanho.Ordem
            };

        if (filtro.MarcaId is not null)
        {
            consulta = consulta.Where(item => item.Produto.MarcaId == filtro.MarcaId.Value);
        }

        if (filtro.TamanhoId is not null)
        {
            consulta = consulta.Where(item => item.Produto.TamanhoId == filtro.TamanhoId.Value);
        }

        if (filtro.Ativo is not null)
        {
            consulta = consulta.Where(item => item.Produto.Ativo == filtro.Ativo.Value);
        }

        return await consulta
            .OrderBy(item => item.MarcaNome)
            .ThenBy(item => item.TamanhoOrdem)
            .ThenBy(item => item.Produto.Descricao)
            .Select(item => new ProdutoDto(
                item.Produto.Id,
                item.Produto.Descricao,
                item.Produto.MarcaId,
                item.MarcaNome,
                item.Produto.TamanhoId,
                item.TamanhoDescricao,
                item.Produto.UnidadesPorPacote,
                item.Produto.Ativo))
            .ToListAsync(cancellationToken);
    }

    public Task<Produto?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _banco.Produtos.FirstOrDefaultAsync(produto => produto.Id == id, cancellationToken);
    }

    public Task<bool> ExisteAsync(
        Guid marcaId,
        Guid tamanhoId,
        string descricao,
        Guid? ignorarId = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _banco.Produtos.Where(produto =>
            produto.MarcaId == marcaId
            && produto.TamanhoId == tamanhoId
            && produto.Descricao == descricao);

        if (ignorarId is not null)
        {
            consulta = consulta.Where(produto => produto.Id != ignorarId.Value);
        }

        return consulta.AnyAsync(cancellationToken);
    }

    public void Adicionar(Produto produto)
    {
        _banco.Produtos.Add(produto);
    }

    public void Remover(Produto produto)
    {
        _banco.Produtos.Remove(produto);
    }
}