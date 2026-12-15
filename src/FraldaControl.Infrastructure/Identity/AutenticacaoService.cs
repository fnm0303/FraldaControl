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

    public Task SairAsync()
    {
        return _signInManager.SignOutAsync();
    }
}