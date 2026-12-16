using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

internal static class ConsultaMovimentacoesExtensions
{
    public static IQueryable<MovimentacaoDto> ProjetarDto(
        this IQueryable<MovimentacaoEstoque> movimentacoes,
        FraldaControlDbContext banco)
    {
        return
            from movimentacao in movimentacoes
            join produto in banco.Produtos.AsNoTracking() on movimentacao.ProdutoId equals produto.Id
            join marca in banco.Marcas.AsNoTracking() on produto.MarcaId equals marca.Id
            join tamanho in banco.Tamanhos.AsNoTracking() on produto.TamanhoId equals tamanho.Id
            join usuario in banco.Users.AsNoTracking() on movimentacao.RegistradoPorUsuarioId equals usuario.Id
            select new MovimentacaoDto(
                movimentacao.Id,
                movimentacao.ProdutoId,
                produto.Descricao,
                marca.Nome,
                tamanho.Descricao,
                produto.Ativo,
                produto.UnidadesPorPacote,
                movimentacao.Tipo,
                movimentacao.Embalagem,
                movimentacao.Quantidade,
                movimentacao.QuantidadeUnidades,
                movimentacao.DataHora,
                movimentacao.ValorCentavos,
                movimentacao.Motivo,
                movimentacao.RegistradoPorUsuarioId,
                usuario.NomeCompleto);
    }
}