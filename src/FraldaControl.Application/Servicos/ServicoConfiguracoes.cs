using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoConfiguracoes
{
    private readonly IConfiguracaoGlobalRepositorio _globais;
    private readonly IConfiguracaoEstoqueRepositorio _produtos;
    private readonly IConsultaEstoqueRepositorio _consulta;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;

    public ServicoConfiguracoes(
        IConfiguracaoGlobalRepositorio globais,
        IConfiguracaoEstoqueRepositorio produtos,
        IConsultaEstoqueRepositorio consulta,
        IUnidadeDeTrabalho unidadeDeTrabalho)
    {
        _globais = globais;
        _produtos = produtos;
        _consulta = consulta;
        _unidadeDeTrabalho = unidadeDeTrabalho;
    }

    public async Task<ConfiguracaoGlobalDto> ObterGlobalAsync(CancellationToken cancellationToken = default)
    {
        var configuracao = await _globais.ObterAsync(cancellationToken);

        return configuracao is null
            ? new ConfiguracaoGlobalDto(
                ConfiguracaoGlobal.EstoqueMinimoInicial,
                ConfiguracaoGlobal.EstoqueIdealInicial)
            : new ConfiguracaoGlobalDto(
                configuracao.EstoqueMinimoPadrao,
                configuracao.EstoqueIdealPadrao);
    }

    public async Task<Result> AtualizarGlobalAsync(
        int estoqueMinimoPadrao,
        int estoqueIdealPadrao,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var configuracao = await _globais.ObterParaEdicaoAsync(cancellationToken);

            if (configuracao is null)
            {
                configuracao = new ConfiguracaoGlobal();
                configuracao.AtualizarLimites(estoqueMinimoPadrao, estoqueIdealPadrao);
                _globais.Adicionar(configuracao);
            }
            else
            {
                configuracao.AtualizarLimites(estoqueMinimoPadrao, estoqueIdealPadrao);
            }

            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);
            return Result.Ok();
        }
        catch (DomainException excecao)
        {
            return Result.Falha(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<IReadOnlyList<ConfiguracaoProdutoDto>> ListarProdutosAsync(
        FiltroProdutos? filtro = null,
        CancellationToken cancellationToken = default)
    {
        var configuracaoGlobal = await ObterGlobalAsync(cancellationToken);
        var produtos = await _consulta.ListarProdutosAsync(filtro ?? new FiltroProdutos(), cancellationToken);

        return produtos
            .Select(produto => Mapear(produto, configuracaoGlobal))
            .ToList();
    }

    public async Task<ConfiguracaoProdutoDto?> ObterProdutoAsync(
        Guid produtoId,
        CancellationToken cancellationToken = default)
    {
        var configuracaoGlobal = await ObterGlobalAsync(cancellationToken);
        var produto = await _consulta.ObterProdutoAsync(produtoId, cancellationToken);

        return produto is null ? null : Mapear(produto, configuracaoGlobal);
    }

    public async Task<Result> DefinirProdutoAsync(
        Guid produtoId,
        int estoqueMinimo,
        int estoqueIdeal,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _consulta.ObterProdutoAsync(produtoId, cancellationToken) is null)
            {
                return Result.Falha(CodigosErro.ProdutoNaoEncontrado, "Produto não encontrado.");
            }

            var configuracao = await _produtos.ObterAsync(produtoId, cancellationToken);

            if (configuracao is null)
            {
                configuracao = new ConfiguracaoEstoque(produtoId, estoqueMinimo, estoqueIdeal);
                _produtos.Adicionar(configuracao);
            }
            else
            {
                configuracao.AtualizarLimites(estoqueMinimo, estoqueIdeal);
            }

            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);
            return Result.Ok();
        }
        catch (DomainException excecao)
        {
            return Result.Falha(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<Result> RemoverProdutoAsync(Guid produtoId, CancellationToken cancellationToken = default)
    {
        var configuracao = await _produtos.ObterAsync(produtoId, cancellationToken);

        if (configuracao is null)
        {
            return Result.Ok();
        }

        _produtos.Remover(configuracao);
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);
        return Result.Ok();
    }

    private static ConfiguracaoProdutoDto Mapear(ProdutoSaldoDto produto, ConfiguracaoGlobalDto configuracaoGlobal)
    {
        var possuiConfiguracao = produto.EstoqueMinimoProprio is not null && produto.EstoqueIdealProprio is not null;

        return new ConfiguracaoProdutoDto(
            produto.Id,
            produto.Descricao,
            produto.MarcaNome,
            produto.TamanhoDescricao,
            produto.Ativo,
            produto.EstoqueMinimoProprio ?? configuracaoGlobal.EstoqueMinimoPadrao,
            produto.EstoqueIdealProprio ?? configuracaoGlobal.EstoqueIdealPadrao,
            possuiConfiguracao,
            produto.EstoqueMinimoProprio,
            produto.EstoqueIdealProprio);
    }
}