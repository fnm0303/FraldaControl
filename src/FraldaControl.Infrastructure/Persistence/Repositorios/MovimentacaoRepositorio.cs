using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class MovimentacaoRepositorio : IMovimentacaoRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public MovimentacaoRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public Task<MovimentacaoEstoque?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _banco.MovimentacoesEstoque.FirstOrDefaultAsync(
            movimentacao => movimentacao.Id == id,
            cancellationToken);
    }

    public Task<MovimentacaoDto?> ObterDtoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _banco.MovimentacoesEstoque
            .AsNoTracking()
            .Where(movimentacao => movimentacao.Id == id)
            .ProjetarDto(_banco)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PaginaMovimentacoesDto> ListarAsync(
        FiltroMovimentacoes filtro,
        int tamanhoPagina,
        CancellationToken cancellationToken = default)
    {
        var pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        var tamanho = tamanhoPagina < 1 ? 1 : tamanhoPagina;

        var consulta = _banco.MovimentacoesEstoque.AsNoTracking();

        if (filtro.ProdutoId is not null)
        {
            consulta = consulta.Where(movimentacao => movimentacao.ProdutoId == filtro.ProdutoId.Value);
        }

        if (filtro.Tipo is not null)
        {
            consulta = consulta.Where(movimentacao => movimentacao.Tipo == filtro.Tipo.Value);
        }

        if (filtro.InicioUtc is not null)
        {
            consulta = consulta.Where(movimentacao => movimentacao.DataHora >= filtro.InicioUtc.Value);
        }

        if (filtro.FimUtc is not null)
        {
            consulta = consulta.Where(movimentacao => movimentacao.DataHora < filtro.FimUtc.Value);
        }

        if (filtro.UsuarioId is not null)
        {
            consulta = consulta.Where(movimentacao => movimentacao.RegistradoPorUsuarioId == filtro.UsuarioId.Value);
        }

        var totalItens = await consulta.CountAsync(cancellationToken);

        var itens = await consulta
            .OrderByDescending(movimentacao => movimentacao.DataHora)
            .ThenByDescending(movimentacao => movimentacao.Id)
            .ProjetarDto(_banco)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(cancellationToken);

        return new PaginaMovimentacoesDto(itens, pagina, tamanho, totalItens);
    }

    public async Task<int> ObterSaldoAsync(Guid produtoId, CancellationToken cancellationToken = default)
    {
        return await _banco.MovimentacoesEstoque
            .AsNoTracking()
            .Where(movimentacao => movimentacao.ProdutoId == produtoId)
            .SumAsync(
                movimentacao => movimentacao.Tipo == TipoMovimentacao.Entrada
                    ? movimentacao.QuantidadeUnidades
                    : -movimentacao.QuantidadeUnidades,
                cancellationToken);
    }

    public Task<bool> ExisteParaProdutoAsync(Guid produtoId, CancellationToken cancellationToken = default)
    {
        return _banco.MovimentacoesEstoque
            .AsNoTracking()
            .AnyAsync(movimentacao => movimentacao.ProdutoId == produtoId, cancellationToken);
    }

    public void Adicionar(MovimentacaoEstoque movimentacao)
    {
        _banco.MovimentacoesEstoque.Add(movimentacao);
    }

    public void Remover(MovimentacaoEstoque movimentacao)
    {
        _banco.MovimentacoesEstoque.Remove(movimentacao);
    }
}