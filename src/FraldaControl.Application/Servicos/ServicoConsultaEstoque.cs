using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;
using FraldaControl.Domain.Servicos;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoConsultaEstoque
{
    private const int QuantidadeUltimasMovimentacoes = 10;

    private readonly IConsultaEstoqueRepositorio _consulta;
    private readonly IConfiguracaoGlobalRepositorio _configuracoes;

    public ServicoConsultaEstoque(
        IConsultaEstoqueRepositorio consulta,
        IConfiguracaoGlobalRepositorio configuracoes)
    {
        _consulta = consulta;
        _configuracoes = configuracoes;
    }

    public async Task<IReadOnlyList<ProdutoEstoqueDto>> ListarProdutosAsync(
        FiltroProdutos? filtro = null,
        CancellationToken cancellationToken = default)
    {
        var configuracao = await ObterConfiguracaoAsync(cancellationToken);
        var filtroEfetivo = filtro ?? new FiltroProdutos();
        var produtos = await _consulta.ListarProdutosAsync(filtroEfetivo, cancellationToken);
        var resultado = produtos
            .Select(produto => MapearProduto(produto, configuracao))
            .ToList();

        if (filtroEfetivo.Situacao is { } situacao)
        {
            resultado = resultado
                .Where(produto => produto.Situacao == situacao)
                .ToList();
        }

        return resultado;
    }

    public async Task<ProdutoEstoqueDto?> ObterProdutoAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var configuracao = await ObterConfiguracaoAsync(cancellationToken);
        var produto = await _consulta.ObterProdutoAsync(id, cancellationToken);

        return produto is null ? null : MapearProduto(produto, configuracao);
    }

    public async Task<ProdutoDetalhesEstoqueDto?> ObterDetalhesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var configuracao = await ObterConfiguracaoAsync(cancellationToken);
        var produto = await _consulta.ObterProdutoAsync(id, cancellationToken);

        if (produto is null)
        {
            return null;
        }

        var historico = await _consulta.ListarMovimentacoesPorProdutoAsync(id, cancellationToken);

        return new ProdutoDetalhesEstoqueDto(MapearProduto(produto, configuracao), historico);
    }

    public async Task<DashboardDto> ObterDashboardAsync(CancellationToken cancellationToken = default)
    {
        var configuracao = await ObterConfiguracaoAsync(cancellationToken);
        var produtos = (await _consulta.ListarProdutosAsync(new FiltroProdutos(), cancellationToken))
            .Select(produto => MapearProduto(produto, configuracao))
            .ToList();

        var ativos = produtos.Where(produto => produto.Ativo).ToList();
        var totalUnidades = produtos.Sum(produto => (long)Math.Max(0, produto.SaldoUnidades));
        var criticos = ativos.Count(produto => produto.Situacao == SituacaoEstoque.Critico);
        var atencao = ativos.Count(produto => produto.Situacao == SituacaoEstoque.Atencao);

        var precisaRepor = ativos
            .Where(produto => produto.Situacao is SituacaoEstoque.Critico or SituacaoEstoque.Atencao)
            .OrderBy(produto => produto.SaldoUnidades - produto.EstoqueMinimo)
            .ThenBy(produto => produto.Descricao, StringComparer.OrdinalIgnoreCase)
            .ThenBy(produto => produto.Id)
            .Select(produto => new ItemReposicaoDto(
                produto.Id,
                produto.Descricao,
                produto.MarcaNome,
                produto.TamanhoDescricao,
                produto.UnidadesPorPacote,
                produto.SaldoUnidades,
                produto.PacotesFechados,
                produto.UnidadesAvulsas,
                produto.EstoqueMinimo,
                produto.EstoqueIdeal,
                produto.Situacao!.Value))
            .ToList();

        var ultimasMovimentacoes = await _consulta.ListarUltimasMovimentacoesAsync(
            QuantidadeUltimasMovimentacoes,
            cancellationToken);

        return new DashboardDto(
            totalUnidades,
            ativos.Count,
            criticos,
            atencao,
            precisaRepor,
            ultimasMovimentacoes);
    }

    private async Task<ConfiguracaoGlobalDto> ObterConfiguracaoAsync(CancellationToken cancellationToken)
    {
        var configuracao = await _configuracoes.ObterAsync(cancellationToken);

        return configuracao is null
            ? new ConfiguracaoGlobalDto(
                ConfiguracaoGlobal.EstoqueMinimoInicial,
                ConfiguracaoGlobal.EstoqueIdealInicial)
            : new ConfiguracaoGlobalDto(
                configuracao.EstoqueMinimoPadrao,
                configuracao.EstoqueIdealPadrao);
    }

    private static ProdutoEstoqueDto MapearProduto(
        ProdutoSaldoDto produto,
        ConfiguracaoGlobalDto configuracao)
    {
        var saldo = Math.Max(0, produto.SaldoUnidades);
        var pacotesFechados = saldo / produto.UnidadesPorPacote;
        var unidadesAvulsas = saldo % produto.UnidadesPorPacote;
        var estoqueMinimo = produto.EstoqueMinimoProprio ?? configuracao.EstoqueMinimoPadrao;
        var estoqueIdeal = produto.EstoqueIdealProprio ?? configuracao.EstoqueIdealPadrao;
        var possuiConfiguracao = produto.EstoqueMinimoProprio is not null && produto.EstoqueIdealProprio is not null;
        var situacao = produto.Ativo
            ? AvaliadorEstoque.ObterSituacao(saldo, estoqueMinimo, estoqueIdeal)
            : (SituacaoEstoque?)null;

        return new ProdutoEstoqueDto(
            produto.Id,
            produto.Descricao,
            produto.MarcaId,
            produto.MarcaNome,
            produto.TamanhoId,
            produto.TamanhoDescricao,
            produto.UnidadesPorPacote,
            produto.Ativo,
            saldo,
            pacotesFechados,
            unidadesAvulsas,
            estoqueMinimo,
            estoqueIdeal,
            situacao,
            produto.PossuiMovimentacoes,
            possuiConfiguracao);
    }
}