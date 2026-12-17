using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoProdutos
{
    private readonly IProdutoRepositorio _produtos;
    private readonly IMarcaRepositorio _marcas;
    private readonly ITamanhoRepositorio _tamanhos;
    private readonly IMovimentacaoRepositorio _movimentacoes;
    private readonly IConfiguracaoEstoqueRepositorio _configuracoesEstoque;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;

    public ServicoProdutos(
        IProdutoRepositorio produtos,
        IMarcaRepositorio marcas,
        ITamanhoRepositorio tamanhos,
        IMovimentacaoRepositorio movimentacoes,
        IConfiguracaoEstoqueRepositorio configuracoesEstoque,
        IUnidadeDeTrabalho unidadeDeTrabalho)
    {
        _produtos = produtos;
        _marcas = marcas;
        _tamanhos = tamanhos;
        _movimentacoes = movimentacoes;
        _configuracoesEstoque = configuracoesEstoque;
        _unidadeDeTrabalho = unidadeDeTrabalho;
    }

    public Task<IReadOnlyList<ProdutoDto>> ListarAsync(
        FiltroProdutos? filtro = null,
        CancellationToken cancellationToken = default)
    {
        return _produtos.ListarAsync(filtro ?? new FiltroProdutos(), cancellationToken);
    }

    public async Task<ProdutoEdicaoDto?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var produto = await _produtos.ObterAsync(id, cancellationToken);

        return produto is null
            ? null
            : new ProdutoEdicaoDto(
                produto.Id,
                produto.Descricao,
                produto.MarcaId,
                produto.TamanhoId,
                produto.UnidadesPorPacote,
                produto.Ativo);
    }

    public async Task<Result<Guid>> CriarAsync(
        Guid marcaId,
        Guid tamanhoId,
        string descricao,
        int unidadesPorPacote,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var produto = new Produto(marcaId, tamanhoId, descricao, unidadesPorPacote);

            var erroVinculo = await ValidarVinculosAsync(
                marcaId,
                tamanhoId,
                verificarMarca: true,
                verificarTamanho: true,
                cancellationToken);

            if (erroVinculo is not null)
            {
                return Result.Falha<Guid>(erroVinculo.Codigo, erroVinculo.Mensagem);
            }

            if (await _produtos.ExisteAsync(marcaId, tamanhoId, produto.Descricao, null, cancellationToken))
            {
                return Result.Falha<Guid>(CodigosErro.ProdutoDuplicado, MensagemProdutoDuplicado());
            }

            _produtos.Adicionar(produto);
            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

            return Result.Ok(produto.Id);
        }
        catch (DomainException excecao)
        {
            return Result.Falha<Guid>(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<Result> AtualizarAsync(
        Guid id,
        Guid marcaId,
        Guid tamanhoId,
        string descricao,
        int unidadesPorPacote,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var produto = await _produtos.ObterAsync(id, cancellationToken);

            if (produto is null)
            {
                return NaoEncontrado();
            }

            // Valida as invariantes e obtém os valores normalizados antes de
            // qualquer consulta, sem alterar a entidade rastreada.
            var dados = new Produto(marcaId, tamanhoId, descricao, unidadesPorPacote);

            var erroVinculo = await ValidarVinculosAsync(
                marcaId,
                tamanhoId,
                verificarMarca: marcaId != produto.MarcaId,
                verificarTamanho: tamanhoId != produto.TamanhoId,
                cancellationToken);

            if (erroVinculo is not null)
            {
                return Result.Falha(erroVinculo.Codigo, erroVinculo.Mensagem);
            }

            if (await _produtos.ExisteAsync(marcaId, tamanhoId, dados.Descricao, id, cancellationToken))
            {
                return Result.Falha(CodigosErro.ProdutoDuplicado, MensagemProdutoDuplicado());
            }

            produto.Atualizar(dados.MarcaId, dados.TamanhoId, dados.Descricao, dados.UnidadesPorPacote);
            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

            return Result.Ok();
        }
        catch (DomainException excecao)
        {
            return Result.Falha(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<Result> DesativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var produto = await _produtos.ObterAsync(id, cancellationToken);

        if (produto is null)
        {
            return NaoEncontrado();
        }

        produto.Desativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ReativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var produto = await _produtos.ObterAsync(id, cancellationToken);

        if (produto is null)
        {
            return NaoEncontrado();
        }

        produto.Reativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var produto = await _produtos.ObterAsync(id, cancellationToken);

        if (produto is null)
        {
            return NaoEncontrado();
        }

        if (await _movimentacoes.ExisteParaProdutoAsync(id, cancellationToken)
            || await _configuracoesEstoque.ExisteParaProdutoAsync(id, cancellationToken))
        {
            return Result.Falha(
                CodigosErro.ProdutoEmUso,
                "O produto possui movimentações ou configuração de estoque e não pode ser excluído. "
                + "Desative-o para removê-lo das operações ativas.");
        }

        _produtos.Remover(produto);
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    private async Task<ErroVinculo?> ValidarVinculosAsync(
        Guid marcaId,
        Guid tamanhoId,
        bool verificarMarca,
        bool verificarTamanho,
        CancellationToken cancellationToken)
    {
        if (verificarMarca)
        {
            var marca = await _marcas.ObterAsync(marcaId, cancellationToken);

            if (marca is null)
            {
                return new ErroVinculo(CodigosErro.MarcaNaoEncontrada, "A marca selecionada não existe.");
            }

            if (!marca.Ativo)
            {
                return new ErroVinculo(
                    CodigosErro.MarcaInativa,
                    "A marca selecionada está inativa. Escolha uma marca ativa.");
            }
        }

        if (verificarTamanho)
        {
            var tamanho = await _tamanhos.ObterAsync(tamanhoId, cancellationToken);

            if (tamanho is null)
            {
                return new ErroVinculo(CodigosErro.TamanhoNaoEncontrado, "O tamanho selecionado não existe.");
            }

            if (!tamanho.Ativo)
            {
                return new ErroVinculo(
                    CodigosErro.TamanhoInativo,
                    "O tamanho selecionado está inativo. Escolha um tamanho ativo.");
            }
        }

        return null;
    }

    private static Result NaoEncontrado()
    {
        return Result.Falha(CodigosErro.NaoEncontrado, "Produto não encontrado.");
    }

    private static string MensagemProdutoDuplicado()
    {
        return "Já existe um produto com essa marca, tamanho e descrição.";
    }

    private sealed record ErroVinculo(string Codigo, string Mensagem);
}