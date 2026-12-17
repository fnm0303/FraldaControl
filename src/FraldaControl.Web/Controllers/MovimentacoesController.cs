using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;
using FraldaControl.Web.Apresentacao;
using FraldaControl.Web.ViewModels.Movimentacoes;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize]
[Route("movimentacoes")]
public class MovimentacoesController : Controller
{
    private readonly ServicoMovimentacoes _servicoMovimentacoes;
    private readonly ServicoConsultaEstoque _consultaEstoque;
    private readonly TimeProvider _relogio;

    public MovimentacoesController(
        ServicoMovimentacoes servicoMovimentacoes,
        ServicoConsultaEstoque consultaEstoque,
        TimeProvider relogio)
    {
        _servicoMovimentacoes = servicoMovimentacoes;
        _consultaEstoque = consultaEstoque;
        _relogio = relogio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        Guid? produtoId,
        TipoMovimentacao? tipo,
        string? inicio,
        string? fim,
        Guid? usuarioId,
        int pagina = 1,
        CancellationToken cancellationToken = default)
    {
        var inicioData = ApresentacaoEstoque.TentarConverterData(inicio);
        var fimData = ApresentacaoEstoque.TentarConverterData(fim);

        var filtro = new FiltroMovimentacoes(
            produtoId,
            tipo,
            inicioData is null ? null : ApresentacaoEstoque.ParaUtc(inicioData.Value),
            fimData is null ? null : ApresentacaoEstoque.ParaUtc(fimData.Value.AddDays(1)),
            usuarioId,
            pagina);

        var paginaMovimentacoes = await _servicoMovimentacoes.ListarAsync(filtro, cancellationToken);
        var produtos = await _consultaEstoque.ListarProdutosAsync(new FiltroProdutos(), cancellationToken);
        var usuarios = await _servicoMovimentacoes.ListarUsuariosAsync(cancellationToken);

        return View(new MovimentacaoListaViewModel
        {
            Pagina = paginaMovimentacoes,
            Produtos = produtos,
            Usuarios = usuarios,
            ProdutoId = produtoId,
            Tipo = tipo,
            Inicio = inicioData,
            Fim = fimData,
            UsuarioId = usuarioId
        });
    }

    [HttpGet("nova")]
    public async Task<IActionResult> Nova(
        Guid? produtoId,
        TipoMovimentacao? tipo,
        CancellationToken cancellationToken)
    {
        var modelo = await PrepararFormularioAsync(
            new MovimentacaoFormViewModel
            {
                ProdutoId = produtoId,
                Tipo = tipo ?? TipoMovimentacao.Entrada,
                DataHora = ApresentacaoEstoque.FormatarDataHoraInput(_relogio.GetUtcNow())
            },
            cancellationToken);

        return View("Formulario", modelo);
    }

    [HttpPost("nova")]
    public async Task<IActionResult> Criar(
        MovimentacaoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        var dados = ValidarEConverter(modelo);

        if (dados is null)
        {
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        var resultado = await _servicoMovimentacoes.CriarAsync(dados, cancellationToken);

        if (!resultado.Sucesso)
        {
            AdicionarErro(resultado);
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        TempData["Sucesso"] = "Movimentação registrada com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var movimentacao = await _servicoMovimentacoes.ObterAsync(id, cancellationToken);

        if (movimentacao is null)
        {
            TempData["Erro"] = "Movimentação não encontrada.";
            return RedirectToAction(nameof(Index));
        }

        var modelo = await PrepararFormularioAsync(
            new MovimentacaoFormViewModel
            {
                Id = movimentacao.Id,
                ProdutoId = movimentacao.ProdutoId,
                Tipo = movimentacao.Tipo,
                Embalagem = movimentacao.Embalagem,
                Quantidade = movimentacao.Quantidade,
                DataHora = ApresentacaoEstoque.FormatarDataHoraInput(movimentacao.DataHora),
                ValorReais = ApresentacaoEstoque.FormatarValorInput(movimentacao.ValorCentavos),
                Motivo = movimentacao.Motivo
            },
            cancellationToken);

        return View("Formulario", modelo);
    }

    [HttpPost("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Atualizar(
        Guid id,
        MovimentacaoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Id = id;
        var dados = ValidarEConverter(modelo);

        if (dados is null)
        {
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        var resultado = await _servicoMovimentacoes.AtualizarAsync(id, dados, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Movimentação atualizada com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        if (resultado.Codigo == CodigosErro.MovimentacaoNaoEncontrada)
        {
            TempData["Erro"] = resultado.Mensagem;
            return RedirectToAction(nameof(Index));
        }

        AdicionarErro(resultado);
        await PrepararFormularioAsync(modelo, cancellationToken);
        return View("Formulario", modelo);
    }

    [HttpPost("{id:guid}/excluir")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servicoMovimentacoes.ExcluirAsync(id, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Movimentação excluída.";
        }
        else
        {
            TempData["Erro"] = resultado.Mensagem;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<MovimentacaoFormViewModel> PrepararFormularioAsync(
        MovimentacaoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Produtos = await _consultaEstoque.ListarProdutosAsync(
            new FiltroProdutos(),
            cancellationToken);

        return modelo;
    }

    private DadosMovimentacao? ValidarEConverter(MovimentacaoFormViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return null;
        }

        if (!ApresentacaoEstoque.TentarConverterDataHora(
                modelo.DataHora,
                out var dataHoraUtc,
                out var erroDataHora))
        {
            ModelState.AddModelError(nameof(MovimentacaoFormViewModel.DataHora), erroDataHora!);
        }

        if (!ApresentacaoEstoque.TentarConverterValorReais(
                modelo.ValorReais,
                out var valorReais,
                out var erroValor))
        {
            ModelState.AddModelError(nameof(MovimentacaoFormViewModel.ValorReais), erroValor!);
        }

        if (!ModelState.IsValid)
        {
            return null;
        }

        return new DadosMovimentacao(
            modelo.ProdutoId!.Value,
            modelo.Tipo,
            modelo.Embalagem,
            modelo.Quantidade,
            dataHoraUtc,
            valorReais,
            modelo.Motivo);
    }

    private void AdicionarErro(Result resultado)
    {
        var campo = resultado.Codigo switch
        {
            CodigosErro.ProdutoNaoEncontrado or CodigosErro.ProdutoInativo =>
                nameof(MovimentacaoFormViewModel.ProdutoId),
            CodigosErro.DataHoraFutura => nameof(MovimentacaoFormViewModel.DataHora),
            CodigosErro.EstoqueInsuficiente => nameof(MovimentacaoFormViewModel.Quantidade),
            _ => string.Empty
        };

        ModelState.AddModelError(campo, resultado.Mensagem);
    }
}