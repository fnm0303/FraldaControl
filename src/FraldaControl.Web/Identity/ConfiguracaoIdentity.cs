using Microsoft.AspNetCore.Identity;

namespace FraldaControl.Web.Identity;

public static class ConfiguracaoIdentity
{
    public static void Configurar(IServiceCollection servicos, IWebHostEnvironment ambiente)
    {
        var ambienteDeDesenvolvimento = ambiente.IsDevelopment() || ambiente.IsEnvironment("Testing");
        var ambienteDeTestes = ambiente.IsEnvironment("Testing");

        servicos.ConfigureApplicationCookie(opcoes =>
        {
            opcoes.Cookie.Name = "FraldaControl.Auth";
            opcoes.Cookie.HttpOnly = true;
            opcoes.Cookie.SameSite = SameSiteMode.Lax;
            opcoes.Cookie.SecurePolicy = ambienteDeDesenvolvimento
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

            opcoes.LoginPath = "/conta/login";
            opcoes.AccessDeniedPath = "/conta/acesso-negado";
            opcoes.ExpireTimeSpan = TimeSpan.FromDays(7);
            opcoes.SlidingExpiration = true;
        });

        servicos.Configure<SecurityStampValidatorOptions>(opcoes =>
            opcoes.ValidationInterval = ambienteDeTestes ? TimeSpan.Zero : TimeSpan.FromMinutes(5));
    }
}