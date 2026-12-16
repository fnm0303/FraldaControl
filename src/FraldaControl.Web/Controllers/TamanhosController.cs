using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Web.ViewModels.Tamanhos;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize]
[Route("tamanhos")]
public class TamanhosController : Controller
{
    private readonly ServicoTamanhos _servico;

    public TamanhosController(ServicoTamanhos servico)
    {
        _servico = servico;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IReadOnlyList<TamanhoDto> tamanhos = await _servico.ListarAsync(ativo: null, cancellationToken);
        return View(tamanhos);
    }

    [HttpGet("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public IActionResult Novo()
    {
        return View("Formulario", new TamanhoFormViewModel());
    }

    [HttpPost("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Criar(TamanhoFormViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Formulario", modelo);
        }

        var resultado = await _servico.CriarAsync(modelo.Descricao, modelo.Ordem, cancellationToken);

        if (!resultado.Sucesso)
        {
            AdicionarErrosDeValidacao(resultado);
            return View("Formulario", modelo);
        }

        TempData["Sucesso"] = "Tamanho cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var tamanho = await _servico.ObterAsync(id, cancellationToken);

        if (tamanho is null)
        {
            TempData["Erro"] = "Tamanho não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        return View("Formulario", new TamanhoFormViewModel
        {
            Id = tamanho.Id,
            Descricao = tamanho.Descricao,
            Ordem = tamanho.Ordem
        });
    }

    [HttpPost("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Atualizar(Guid id, TamanhoFormViewModel modelo, CancellationToken cancellationToken)
    {
        modelo.Id = id;

        if (!ModelState.IsValid)
        {
            return View("Formulario", modelo);
        }

        var resultado = await _servico.AtualizarAsync(id, modelo.Descricao, modelo.Ordem, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Tamanho atualizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        if (resultado.Codigo == CodigosErro.NaoEncontrado)
        {
            TempData["Erro"] = resultado.Mensagem;
            return RedirectToAction(nameof(Index));
        }

        AdicionarErrosDeValidacao(resultado);
        return View("Formulario", modelo);
    }

    [HttpPost("{id:guid}/desativar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.DesativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Tamanho desativado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/reativar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.ReativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Tamanho reativado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/excluir")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.ExcluirAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Tamanho excluído.");
        return RedirectToAction(nameof(Index));
    }

    private void AdicionarErrosDeValidacao(Result resultado)
    {
        var campo = resultado.Codigo switch
        {
            CodigosErro.DescricaoDuplicada or CodigosErro.DadosInvalidos => nameof(TamanhoFormViewModel.Descricao),
            CodigosErro.OrdemDuplicada => nameof(TamanhoFormViewModel.Ordem),
            _ => string.Empty
        };

        ModelState.AddModelError(campo, resultado.Mensagem);
    }

    private void DefinirMensagem(Result resultado, string mensagemSucesso)
    {
        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = mensagemSucesso;
        }
        else
        {
            TempData["Erro"] = resultado.Mensagem;
        }
    }
}