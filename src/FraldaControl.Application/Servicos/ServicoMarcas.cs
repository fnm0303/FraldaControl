using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoMarcas
{
    private readonly IMarcaRepositorio _marcas;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;

    public ServicoMarcas(IMarcaRepositorio marcas, IUnidadeDeTrabalho unidadeDeTrabalho)
    {
        _marcas = marcas;
        _unidadeDeTrabalho = unidadeDeTrabalho;
    }

    public Task<IReadOnlyList<MarcaDto>> ListarAsync(
        bool? ativo = null,
        CancellationToken cancellationToken = default)
    {
        return _marcas.ListarAsync(ativo, cancellationToken);
    }

    public async Task<MarcaDto?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var marca = await _marcas.ObterAsync(id, cancellationToken);

        return marca is null ? null : new MarcaDto(marca.Id, marca.Nome, marca.Ativo);
    }

    public async Task<Result<Guid>> CriarAsync(string nome, CancellationToken cancellationToken = default)
    {
        try
        {
            var marca = new Marca(nome);

            if (await _marcas.ExisteNomeAsync(marca.Nome, null, cancellationToken))
            {
                return Result.Falha<Guid>(CodigosErro.NomeDuplicado, MensagemNomeDuplicado(marca.Nome));
            }

            _marcas.Adicionar(marca);
            await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

            return Result.Ok(marca.Id);
        }
        catch (DomainException excecao)
        {
            return Result.Falha<Guid>(CodigosErro.DadosInvalidos, excecao.Message);
        }
    }

    public async Task<Result> AtualizarAsync(Guid id, string nome, CancellationToken cancellationToken = default)
    {
        try
        {
            var marca = await _marcas.ObterAsync(id, cancellationToken);

            if (marca is null)
            {
                return NaoEncontrada();
            }

            var nomeNormalizado = nome?.Trim() ?? string.Empty;

            if (await _marcas.ExisteNomeAsync(nomeNormalizado, id, cancellationToken))
            {
                return Result.Falha(CodigosErro.NomeDuplicado, MensagemNomeDuplicado(nomeNormalizado));
            }

            marca.Renomear(nomeNormalizado);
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
        var marca = await _marcas.ObterAsync(id, cancellationToken);

        if (marca is null)
        {
            return NaoEncontrada();
        }

        marca.Desativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ReativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var marca = await _marcas.ObterAsync(id, cancellationToken);

        if (marca is null)
        {
            return NaoEncontrada();
        }

        marca.Reativar();
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var marca = await _marcas.ObterAsync(id, cancellationToken);

        if (marca is null)
        {
            return NaoEncontrada();
        }

        if (await _marcas.PossuiProdutosAsync(id, cancellationToken))
        {
            return Result.Falha(
                CodigosErro.MarcaEmUso,
                "A marca não pode ser excluída porque possui produtos vinculados. Desative-a para impedir novos cadastros.");
        }

        _marcas.Remover(marca);
        await _unidadeDeTrabalho.SalvarAlteracoesAsync(cancellationToken);

        return Result.Ok();
    }

    private static Result NaoEncontrada()
    {
        return Result.Falha(CodigosErro.NaoEncontrado, "Marca não encontrada.");
    }

    private static string MensagemNomeDuplicado(string nome)
    {
        return $"Já existe uma marca com o nome \"{nome}\".";
    }
}