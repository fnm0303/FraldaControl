using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoTamanhos
{
    private readonly ITamanhoRepositorio _tamanhos;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;

    public ServicoTamanhos(ITamanhoRepositorio tamanhos, IUnidadeDeTrabalho unidadeDeTrabalho)
    {
        _tamanhos = tamanhos;
        _unidadeDeTrabalho = unidadeDeTrabalho;
    }

    public Task<IReadOnlyList<TamanhoDto>> ListarAsync(
        bool? ativo = null,
        CancellationToken cancellationToken = default)
    {
        return _tamanhos.ListarAsync(ativo, cancellationToken);
    }

    public async Task<TamanhoDto?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tamanho = await _tamanhos.ObterAsync(id, cancellationToken);

        return tamanho is null
            ? null
            : new TamanhoDto(tamanho.Id, tamanho.Descricao, tamanho.Ordem, tamanho.Ativo);
    }

    public async Task<Result<Guid>> CriarAsync(
        string descricao,
        int ordem,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tamanho = new Tamanho(descricao, ordem);

            if (await _tamanhos.ExisteDescricaoAsync(tamanho.Descricao, null, cancellationToken))
            {
                return Result.Falha<Guid>(
                    CodigosErro.DescricaoDuplicada,
                    MensagemDescricaoDuplicada(tamanho.Descricao));
            }

            if (await _tamanhos.ExisteOrdemAsync(tamanho.Ordem, null, cancellationToken))
            {
                return Result.Falha<Guid>(CodigosErro.OrdemDuplicada, MensagemOrdemDuplicada(tamanho.Ordem));
            }

            _tamanhos.Adicionar(tamanho);
            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

            return Result.Ok(tamanho.Id);
        }
        catch (DomainException excecao)
        {
            return Result.Falha<Guid>(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<Result> AtualizarAsync(
        Guid id,
        string descricao,
        int ordem,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tamanho = await _tamanhos.ObterAsync(id, cancellationToken);

            if (tamanho is null)
            {
                return NaoEncontrado();
            }

            var descricaoNormalizada = descricao?.Trim() ?? string.Empty;

            if (await _tamanhos.ExisteDescricaoAsync(descricaoNormalizada, id, cancellationToken))
            {
                return Result.Falha(
                    CodigosErro.DescricaoDuplicada,
                    MensagemDescricaoDuplicada(descricaoNormalizada));
            }

            if (await _tamanhos.ExisteOrdemAsync(ordem, id, cancellationToken))
            {
                return Result.Falha(CodigosErro.OrdemDuplicada, MensagemOrdemDuplicada(ordem));
            }

            tamanho.Atualizar(descricaoNormalizada, ordem);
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
        var tamanho = await _tamanhos.ObterAsync(id, cancellationToken);

        if (tamanho is null)
        {
            return NaoEncontrado();
        }

        tamanho.Desativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ReativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tamanho = await _tamanhos.ObterAsync(id, cancellationToken);

        if (tamanho is null)
        {
            return NaoEncontrado();
        }

        tamanho.Reativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tamanho = await _tamanhos.ObterAsync(id, cancellationToken);

        if (tamanho is null)
        {
            return NaoEncontrado();
        }

        if (await _tamanhos.PossuiProdutosAsync(id, cancellationToken))
        {
            return Result.Falha(
                CodigosErro.TamanhoEmUso,
                "O tamanho não pode ser excluído porque possui produtos vinculados. Desative-o para impedir novos cadastros.");
        }

        _tamanhos.Remover(tamanho);
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    private static Result NaoEncontrado()
    {
        return Result.Falha(CodigosErro.NaoEncontrado, "Tamanho não encontrado.");
    }

    private static string MensagemDescricaoDuplicada(string descricao)
    {
        return $"Já existe um tamanho com a descrição \"{descricao}\".";
    }

    private static string MensagemOrdemDuplicada(int ordem)
    {
        return $"Já existe um tamanho com a ordem {ordem}.";
    }
}