using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Web.ViewModels.Marcas;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize]
[Route("marcas")]
public class MarcasController : Controller
{
    private readonly ServicoMarcas _servico;

    public MarcasController(ServicoMarcas servico)
    {
        _servico = servico;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IReadOnlyList<MarcaDto> marcas = await _servico.ListarAsync(ativo: null, cancellationToken);
        return View(marcas);
    }

    [HttpGet("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public IActionResult Novo()
    {
        return View("Formulario", new MarcaFormViewModel());
    }

    [HttpPost("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Criar(MarcaFormViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Formulario", modelo);
        }

        var resultado = await _servico.CriarAsync(modelo.Nome, cancellationToken);

        if (!resultado.Sucesso)
        {
            AdicionarErrosDeValidacao(resultado);
            return View("Formulario", modelo);
        }

        TempData["Sucesso"] = "Marca cadastrada com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var marca = await _servico.ObterAsync(id, cancellationToken);

        if (marca is null)
        {
            TempData["Erro"] = "Marca não encontrada.";
            return RedirectToAction(nameof(Index));
        }

        return View("Formulario", new MarcaFormViewModel
        {
            Id = marca.Id,
            Nome = marca.Nome
        });
    }

    [HttpPost("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Atualizar(Guid id, MarcaFormViewModel modelo, CancellationToken cancellationToken)
    {
        modelo.Id = id;

        if (!ModelState.IsValid)
        {
            return View("Formulario", modelo);
        }

        var resultado = await _servico.AtualizarAsync(id, modelo.Nome, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Marca atualizada com sucesso.";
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
        DefinirMensagem(resultado, "Marca desativada.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/reativar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.ReativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Marca reativada.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/excluir")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.ExcluirAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Marca excluída.");
        return RedirectToAction(nameof(Index));
    }

    private void AdicionarErrosDeValidacao(Result resultado)
    {
        var campo = resultado.Codigo switch
        {
            CodigosErro.NomeDuplicado or CodigosErro.DadosInvalidos => nameof(MarcaFormViewModel.Nome),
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