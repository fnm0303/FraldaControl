using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Enums;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class ConsultaEstoqueRepositorio : IConsultaEstoqueRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public ConsultaEstoqueRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IReadOnlyList<ProdutoSaldoDto>> ListarProdutosAsync(
        FiltroProdutos filtro,
        CancellationToken cancellationToken = default)
    {
        return await ConsultarProdutos(null, filtro).ToListAsync(cancellationToken);
    }

    public Task<ProdutoSaldoDto?> ObterProdutoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ConsultarProdutos(id, null).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MovimentacaoDto>> ListarUltimasMovimentacoesAsync(
        int quantidade,
        CancellationToken cancellationToken = default)
    {
        var limite = Math.Max(0, quantidade);

        return await _banco.MovimentacoesEstoque
            .AsNoTracking()
            .OrderByDescending(movimentacao => movimentacao.DataHora)
            .ThenByDescending(movimentacao => movimentacao.Id)
            .ProjetarDto(_banco)
            .Take(limite)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MovimentacaoDto>> ListarMovimentacoesPorProdutoAsync(
        Guid produtoId,
        CancellationToken cancellationToken = default)
    {
        return await _banco.MovimentacoesEstoque
            .AsNoTracking()
            .Where(movimentacao => movimentacao.ProdutoId == produtoId)
            .OrderByDescending(movimentacao => movimentacao.DataHora)
            .ThenByDescending(movimentacao => movimentacao.Id)
            .ProjetarDto(_banco)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<ProdutoSaldoDto> ConsultarProdutos(Guid? id, FiltroProdutos? filtro)
    {
        var consulta =
            from produto in _banco.Produtos.AsNoTracking()
            join marca in _banco.Marcas.AsNoTracking() on produto.MarcaId equals marca.Id
            join tamanho in _banco.Tamanhos.AsNoTracking() on produto.TamanhoId equals tamanho.Id
            join configuracaoEstoque in _banco.ConfiguracoesEstoque.AsNoTracking()
                on produto.Id equals configuracaoEstoque.ProdutoId into configuracoes
            from configuracaoEstoque in configuracoes.DefaultIfEmpty()
            select new
            {
                Produto = produto,
                MarcaNome = marca.Nome,
                TamanhoDescricao = tamanho.Descricao,
                TamanhoOrdem = tamanho.Ordem,
                SaldoUnidades = _banco.MovimentacoesEstoque
                    .Where(movimentacao => movimentacao.ProdutoId == produto.Id)
                    .Sum(movimentacao => movimentacao.Tipo == TipoMovimentacao.Entrada
                        ? movimentacao.QuantidadeUnidades
                        : -movimentacao.QuantidadeUnidades),
                PossuiMovimentacoes = _banco.MovimentacoesEstoque
                    .Any(movimentacao => movimentacao.ProdutoId == produto.Id),
                EstoqueMinimoProprio = (int?)configuracaoEstoque.EstoqueMinimo,
                EstoqueIdealProprio = (int?)configuracaoEstoque.EstoqueIdeal
            };

        if (id is not null)
        {
            consulta = consulta.Where(item => item.Produto.Id == id.Value);
        }

        if (filtro is not null)
        {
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
        }

        return consulta
            .OrderBy(item => item.MarcaNome)
            .ThenBy(item => item.TamanhoOrdem)
            .ThenBy(item => item.Produto.Descricao)
            .ThenBy(item => item.Produto.Id)
            .Select(item => new ProdutoSaldoDto(
                item.Produto.Id,
                item.Produto.Descricao,
                item.Produto.MarcaId,
                item.MarcaNome,
                item.Produto.TamanhoId,
                item.TamanhoDescricao,
                item.Produto.UnidadesPorPacote,
                item.Produto.Ativo,
                item.SaldoUnidades,
                item.PossuiMovimentacoes,
                item.EstoqueMinimoProprio,
                item.EstoqueIdealProprio));
    }
}