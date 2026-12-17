using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Web.ViewModels.Conta;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Route("conta")]
public class ContaController : Controller
{
    private readonly IAutenticacaoService _autenticacao;

    public ContaController(IAutenticacaoService autenticacao)
    {
        _autenticacao = autenticacao;
    }

    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await _autenticacao.EntrarAsync(modelo.Email, modelo.Senha, modelo.LembrarMe, cancellationToken);

        if (resultado == ResultadoAutenticacao.Sucesso)
        {
            if (!string.IsNullOrWhiteSpace(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
            {
                return Redirect(modelo.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        var mensagem = resultado switch
        {
            ResultadoAutenticacao.Bloqueado => "Conta temporariamente bloqueada por excesso de tentativas. Tente novamente em alguns minutos.",
            ResultadoAutenticacao.Inativo => "Usuário inativo. Procure o administrador.",
            _ => "E-mail ou senha inválidos."
        };

        ModelState.AddModelError(string.Empty, mensagem);
        return View(modelo);
    }

    [HttpGet("alterar-senha")]
    [Authorize]
    public IActionResult AlterarSenha()
    {
        return View(new AlterarSenhaViewModel());
    }

    [HttpPost("alterar-senha")]
    [Authorize]
    public async Task<IActionResult> AlterarSenha(AlterarSenhaViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await _autenticacao.AlterarSenhaAsync(
            modelo.SenhaAtual,
            modelo.NovaSenha,
            cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Senha alterada com sucesso.";
            return RedirectToAction("Index", "Home");
        }

        var campo = resultado.Codigo == CodigosErro.SenhaAtualIncorreta
            ? nameof(AlterarSenhaViewModel.SenhaAtual)
            : nameof(AlterarSenhaViewModel.NovaSenha);

        ModelState.AddModelError(campo, resultado.Mensagem);
        return View(modelo);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _autenticacao.SairAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("acesso-negado")]
    [Authorize]
    public IActionResult AcessoNegado()
    {
        return View();
    }
}