using System.Security.Claims;

using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace FraldaControl.Infrastructure.Identity;

public class AutenticacaoService : IAutenticacaoService
{
    private static readonly TimeSpan DuracaoLembrarMe = TimeSpan.FromDays(30);

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly TimeProvider _relogio;

    public AutenticacaoService(SignInManager<ApplicationUser> signInManager, TimeProvider relogio)
    {
        _signInManager = signInManager;
        _relogio = relogio;
    }

    public async Task<ResultadoAutenticacao> EntrarAsync(string email, string senha, bool lembrarMe, CancellationToken cancellationToken = default)
    {
        var usuario = await _signInManager.UserManager.FindByEmailAsync(email);
        if (usuario is null)
        {
            return ResultadoAutenticacao.CredenciaisInvalidas;
        }

        var resultado = await _signInManager.CheckPasswordSignInAsync(usuario, senha, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            var propriedades = new AuthenticationProperties { IsPersistent = lembrarMe };

            if (lembrarMe)
            {
                propriedades.ExpiresUtc = _relogio.GetUtcNow().Add(DuracaoLembrarMe);
            }

            await _signInManager.SignInWithClaimsAsync(usuario, propriedades, Array.Empty<Claim>());
            return ResultadoAutenticacao.Sucesso;
        }

        if (resultado.IsLockedOut)
        {
            return ResultadoAutenticacao.Bloqueado;
        }

        if (resultado.IsNotAllowed)
        {
            return ResultadoAutenticacao.Inativo;
        }

        return ResultadoAutenticacao.CredenciaisInvalidas;
    }

    public async Task<Result> AlterarSenhaAsync(
        string senhaAtual,
        string novaSenha,
        CancellationToken cancellationToken = default)
    {
        var contexto = _signInManager.Context;

        if (contexto?.User is null)
        {
            return Result.Falha(CodigosErro.UsuarioNaoIdentificado, "Usuário não identificado.");
        }

        var usuario = await _signInManager.UserManager.GetUserAsync(contexto.User);

        if (usuario is null)
        {
            return Result.Falha(CodigosErro.UsuarioNaoIdentificado, "Usuário não identificado.");
        }

        if (string.IsNullOrEmpty(senhaAtual))
        {
            return Result.Falha(CodigosErro.SenhaAtualIncorreta, "A senha atual está incorreta.");
        }

        if (string.IsNullOrEmpty(novaSenha))
        {
            return Result.Falha(CodigosErro.SenhaInvalida, "A nova senha é obrigatória.");
        }

        var resultado = await _signInManager.UserManager.ChangePasswordAsync(usuario, senhaAtual, novaSenha);

        if (!resultado.Succeeded)
        {
            if (resultado.Errors.Any(erro => erro.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
            {
                return Result.Falha(CodigosErro.SenhaAtualIncorreta, "A senha atual está incorreta.");
            }

            return Result.Falha(
                CodigosErro.SenhaInvalida,
                string.Join(" ", resultado.Errors.Select(erro => erro.Description)));
        }

        await _signInManager.RefreshSignInAsync(usuario);
        return Result.Ok();
    }

    public Task SairAsync()
    {
        return _signInManager.SignOutAsync();
    }
}