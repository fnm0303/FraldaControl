using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;
using FraldaControl.Web.ViewModels.Usuarios;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize(Roles = Papeis.Admin)]
[Route("usuarios")]
public class UsuariosController : Controller
{
    private readonly IUsuarioAdminService _servico;

    public UsuariosController(IUsuarioAdminService servico)
    {
        _servico = servico;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var usuarios = await _servico.ListarAsync(cancellationToken);
        return View(usuarios);
    }

    [HttpGet("novo")]
    public IActionResult Novo()
    {
        return View(new UsuarioFormViewModel());
    }

    [HttpPost("novo")]
    public async Task<IActionResult> Criar(UsuarioFormViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Novo", modelo);
        }

        var resultado = await _servico.CriarAsync(
            modelo.NomeCompleto,
            modelo.Email,
            modelo.Senha,
            modelo.Papel,
            cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Usuário criado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        AdicionarErro(modelo, resultado.Codigo, resultado.Mensagem);
        return View("Novo", modelo);
    }

    [HttpGet("{id:guid}/redefinir-senha")]
    public async Task<IActionResult> RedefinirSenha(Guid id, CancellationToken cancellationToken)
    {
        var usuario = await ObterUsuarioAsync(id, cancellationToken);

        if (usuario is null)
        {
            TempData["Erro"] = "Usuário não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        return View(new RedefinirSenhaViewModel
        {
            UsuarioId = usuario.Id,
            NomeCompleto = usuario.NomeCompleto,
            Email = usuario.Email
        });
    }

    [HttpPost("{id:guid}/redefinir-senha")]
    public async Task<IActionResult> SalvarNovaSenha(
        Guid id,
        RedefinirSenhaViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.UsuarioId = id;

        if (!ModelState.IsValid)
        {
            await PreencherDadosUsuarioAsync(modelo, cancellationToken);
            return View("RedefinirSenha", modelo);
        }

        var resultado = await _servico.RedefinirSenhaAsync(id, modelo.NovaSenha, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Senha redefinida com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        if (resultado.Codigo == CodigosErro.UsuarioNaoEncontrado)
        {
            TempData["Erro"] = resultado.Mensagem;
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(nameof(RedefinirSenhaViewModel.NovaSenha), resultado.Mensagem);
        await PreencherDadosUsuarioAsync(modelo, cancellationToken);
        return View("RedefinirSenha", modelo);
    }

    [HttpPost("{id:guid}/desativar")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.DesativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Usuário desativado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/reativar")]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.ReativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Usuário reativado.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<UsuarioAdminDto?> ObterUsuarioAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var usuarios = await _servico.ListarAsync(cancellationToken);
        return usuarios.FirstOrDefault(usuario => usuario.Id == id);
    }

    private async Task PreencherDadosUsuarioAsync(
        RedefinirSenhaViewModel modelo,
        CancellationToken cancellationToken)
    {
        var usuario = await ObterUsuarioAsync(modelo.UsuarioId, cancellationToken);

        if (usuario is not null)
        {
            modelo.NomeCompleto = usuario.NomeCompleto;
            modelo.Email = usuario.Email;
        }
    }

    private void AdicionarErro(UsuarioFormViewModel modelo, string codigo, string mensagem)
    {
        var campo = codigo switch
        {
            CodigosErro.EmailDuplicado => nameof(UsuarioFormViewModel.Email),
            CodigosErro.SenhaInvalida => nameof(UsuarioFormViewModel.Senha),
            CodigosErro.PapelInvalido => nameof(UsuarioFormViewModel.Papel),
            _ => string.Empty
        };

        ModelState.AddModelError(campo, mensagem);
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