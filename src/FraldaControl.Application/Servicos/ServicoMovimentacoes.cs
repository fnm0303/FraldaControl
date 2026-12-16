using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Application.Servicos;

public sealed class ServicoMovimentacoes
{
    public const int TamanhoPagina = 50;

    private readonly IMovimentacaoRepositorio _movimentacoes;
    private readonly IProdutoRepositorio _produtos;
    private readonly IUsuarioConsultaRepositorio _usuarios;
    private readonly IExecutorEscritaEstoque _executor;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly ICurrentUserService _usuarioAtual;
    private readonly TimeProvider _relogio;

    public ServicoMovimentacoes(
        IMovimentacaoRepositorio movimentacoes,
        IProdutoRepositorio produtos,
        IUsuarioConsultaRepositorio usuarios,
        IExecutorEscritaEstoque executor,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        ICurrentUserService usuarioAtual,
        TimeProvider relogio)
    {
        _movimentacoes = movimentacoes;
        _produtos = produtos;
        _usuarios = usuarios;
        _executor = executor;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _usuarioAtual = usuarioAtual;
        _relogio = relogio;
    }

    public Task<PaginaMovimentacoesDto> ListarAsync(
        FiltroMovimentacoes? filtro = null,
        CancellationToken cancellationToken = default)
    {
        var filtroNormalizado = filtro ?? new FiltroMovimentacoes();

        if (filtroNormalizado.Pagina < 1)
        {
            filtroNormalizado = filtroNormalizado with { Pagina = 1 };
        }

        return _movimentacoes.ListarAsync(filtroNormalizado, TamanhoPagina, cancellationToken);
    }

    public Task<MovimentacaoDto?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _movimentacoes.ObterDtoAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<UsuarioOpcaoDto>> ListarUsuariosAsync(CancellationToken cancellationToken = default)
    {
        return _usuarios.ListarOpcoesAsync(cancellationToken);
    }

    public Task<Result<Guid>> CriarAsync(
        DadosMovimentacao dados,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _usuarioAtual.UsuarioId;

        if (usuarioId is null || usuarioId == Guid.Empty)
        {
            return Task.FromResult(Result.Falha<Guid>(
                CodigosErro.UsuarioNaoIdentificado,
                "Não foi possível identificar o usuário autenticado."));
        }

        var valor = ConverterValorParaCentavos(dados.ValorReais);

        if (!valor.Sucesso)
        {
            return Task.FromResult(Result.Falha<Guid>(valor.Codigo, valor.Mensagem));
        }

        return _executor.ExecutarAsync(
            async token =>
            {
                var produto = await _produtos.ObterAsync(dados.ProdutoId, token);

                if (produto is null)
                {
                    return Result.Falha<Guid>(
                        CodigosErro.ProdutoNaoEncontrado,
                        "O produto selecionado não existe.");
                }

                if (!produto.Ativo)
                {
                    return Result.Falha<Guid>(
                        CodigosErro.ProdutoInativo,
                        "Produto inativo não recebe novas movimentações.");
                }

                var agora = _relogio.GetUtcNow();

                if (dados.DataHoraUtc.ToUniversalTime() > agora)
                {
                    return Result.Falha<Guid>(
                        CodigosErro.DataHoraFutura,
                        "A data e hora da movimentação não pode ser futura.");
                }

                MovimentacaoEstoque movimentacao;

                try
                {
                    movimentacao = new MovimentacaoEstoque(
                        dados.ProdutoId,
                        dados.Tipo,
                        dados.Embalagem,
                        dados.Quantidade,
                        produto.UnidadesPorPacote,
                        dados.DataHoraUtc,
                        valor.Valor,
                        dados.Motivo,
                        usuarioId.Value,
                        agora);
                }
                catch (DomainException excecao)
                {
                    return Result.Falha<Guid>(CodigosErro.DadosInvalidos, excecao.Message);
                }

                var saldo = await _movimentacoes.ObterSaldoAsync(dados.ProdutoId, token);

                if (movimentacao.EfeitoNoSaldo < 0 && (long)saldo + movimentacao.EfeitoNoSaldo < 0)
                {
                    return Result.Falha<Guid>(
                        CodigosErro.EstoqueInsuficiente,
                        MensagemEstoqueInsuficiente(saldo, movimentacao.QuantidadeUnidades));
                }

                _movimentacoes.Adicionar(movimentacao);
                await _unidadeDeTrabalho.SalvarAlteracoesAsync(token);

                return Result.Ok(movimentacao.Id);
            },
            cancellationToken);
    }

    public Task<Result> AtualizarAsync(
        Guid id,
        DadosMovimentacao dados,
        CancellationToken cancellationToken = default)
    {
        var valor = ConverterValorParaCentavos(dados.ValorReais);

        if (!valor.Sucesso)
        {
            return Task.FromResult(Result.Falha(valor.Codigo, valor.Mensagem));
        }

        return _executor.ExecutarAsync(
            async token =>
            {
                var movimentacao = await _movimentacoes.ObterAsync(id, token);

                if (movimentacao is null)
                {
                    return MovimentacaoNaoEncontrada();
                }

                var produto = await _produtos.ObterAsync(dados.ProdutoId, token);

                if (produto is null)
                {
                    return Result.Falha(
                        CodigosErro.ProdutoNaoEncontrado,
                        "O produto selecionado não existe.");
                }

                var trocouProduto = dados.ProdutoId != movimentacao.ProdutoId;

                if (trocouProduto && !produto.Ativo)
                {
                    return Result.Falha(
                        CodigosErro.ProdutoInativo,
                        "O produto selecionado está inativo. Escolha um produto ativo.");
                }

                var agora = _relogio.GetUtcNow();

                if (dados.DataHoraUtc.ToUniversalTime() > agora)
                {
                    return Result.Falha(
                        CodigosErro.DataHoraFutura,
                        "A data e hora da movimentação não pode ser futura.");
                }

                var produtoAnteriorId = movimentacao.ProdutoId;
                var efeitoAnterior = movimentacao.EfeitoNoSaldo;

                try
                {
                    movimentacao.Atualizar(
                        dados.ProdutoId,
                        dados.Tipo,
                        dados.Embalagem,
                        dados.Quantidade,
                        produto.UnidadesPorPacote,
                        dados.DataHoraUtc,
                        valor.Valor,
                        dados.Motivo,
                        agora);
                }
                catch (DomainException excecao)
                {
                    return Result.Falha(CodigosErro.DadosInvalidos, excecao.Message);
                }

                var efeitoNovo = movimentacao.EfeitoNoSaldo;

                if (produtoAnteriorId == movimentacao.ProdutoId)
                {
                    var saldoAtual = await _movimentacoes.ObterSaldoAsync(produtoAnteriorId, token);
                    var saldoBase = (long)saldoAtual - efeitoAnterior;
                    var saldoResultante = saldoBase + efeitoNovo;

                    if (saldoResultante < 0)
                    {
                        return FalhaSaldoInsuficiente(
                            saldoBase,
                            movimentacao.QuantidadeUnidades,
                            efeitoNovo,
                            saldoResultante);
                    }
                }
                else
                {
                    var saldoAnteriorAtual = await _movimentacoes.ObterSaldoAsync(produtoAnteriorId, token);
                    var saldoAnteriorResultante = (long)saldoAnteriorAtual - efeitoAnterior;

                    if (saldoAnteriorResultante < 0)
                    {
                        return FalhaSaldoNegativoAposAlteracao(saldoAnteriorResultante);
                    }

                    var saldoNovoAtual = await _movimentacoes.ObterSaldoAsync(movimentacao.ProdutoId, token);
                    var saldoNovoResultante = (long)saldoNovoAtual + efeitoNovo;

                    if (saldoNovoResultante < 0)
                    {
                        return FalhaSaldoInsuficiente(
                            saldoNovoAtual,
                            movimentacao.QuantidadeUnidades,
                            efeitoNovo,
                            saldoNovoResultante);
                    }
                }

                await _unidadeDeTrabalho.SalvarAlteracoesAsync(token);

                return Result.Ok();
            },
            cancellationToken);
    }

    public Task<Result> ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _executor.ExecutarAsync(
            async token =>
            {
                var movimentacao = await _movimentacoes.ObterAsync(id, token);

                if (movimentacao is null)
                {
                    return MovimentacaoNaoEncontrada();
                }

                if (movimentacao.Tipo == TipoMovimentacao.Entrada)
                {
                    var saldoAtual = await _movimentacoes.ObterSaldoAsync(movimentacao.ProdutoId, token);
                    var saldoResultante = (long)saldoAtual - movimentacao.EfeitoNoSaldo;

                    if (saldoResultante < 0)
                    {
                        return Result.Falha(
                            CodigosErro.EstoqueInsuficiente,
                            $"Não é possível excluir esta entrada: o saldo ficaria negativo "
                            + $"(saldo atual {saldoAtual}, entrada de {movimentacao.QuantidadeUnidades} un.).");
                    }
                }

                _movimentacoes.Remover(movimentacao);
                await _unidadeDeTrabalho.SalvarAlteracoesAsync(token);

                return Result.Ok();
            },
            cancellationToken);
    }

    private static Result FalhaSaldoInsuficiente(
        long saldoDisponivel,
        int solicitado,
        int efeitoNovo,
        long saldoResultante)
    {
        if (efeitoNovo < 0 && saldoDisponivel >= 0)
        {
            return Result.Falha(
                CodigosErro.EstoqueInsuficiente,
                MensagemEstoqueInsuficiente(saldoDisponivel, solicitado));
        }

        return FalhaSaldoNegativoAposAlteracao(saldoResultante);
    }

    private static Result FalhaSaldoNegativoAposAlteracao(long saldoResultante)
    {
        return Result.Falha(
            CodigosErro.EstoqueInsuficiente,
            $"A alteração deixaria o saldo do produto negativo (saldo resultante: {saldoResultante}).");
    }

    private static Result MovimentacaoNaoEncontrada()
    {
        return Result.Falha(CodigosErro.MovimentacaoNaoEncontrada, "Movimentação não encontrada.");
    }

    private static string MensagemEstoqueInsuficiente(long disponivel, int solicitado)
    {
        return $"Estoque insuficiente: disponível {disponivel}, solicitado {solicitado}.";
    }

    private static Result<long?> ConverterValorParaCentavos(decimal? valorReais)
    {
        if (valorReais is null)
        {
            return Result.Ok<long?>(null);
        }

        if (valorReais < 0)
        {
            return Result.Falha<long?>(
                CodigosErro.DadosInvalidos,
                "O valor da movimentação não pode ser negativo.");
        }

        if (valorReais.Value > long.MaxValue / 100m)
        {
            return Result.Falha<long?>(
                CodigosErro.DadosInvalidos,
                "O valor da movimentação é muito alto.");
        }

        var centavos = decimal.Round(valorReais.Value * 100m, 0, MidpointRounding.AwayFromZero);

        return Result.Ok<long?>((long)centavos);
    }
}