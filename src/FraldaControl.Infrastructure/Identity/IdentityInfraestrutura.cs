using FraldaControl.Application.Abstractions;
using FraldaControl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FraldaControl.Infrastructure.Identity;

public static class IdentityInfraestrutura
{
    public static IServiceCollection AdicionarIdentityFraldaControl(this IServiceCollection servicos)
    {
        servicos.AddScoped<IUsuarioAdminService, UsuarioAdminService>();

        servicos
            .AddIdentity<ApplicationUser, ApplicationRole>(opcoes =>
            {
                opcoes.User.RequireUniqueEmail = true;

                opcoes.SignIn.RequireConfirmedAccount = false;
                opcoes.SignIn.RequireConfirmedEmail = false;
                opcoes.SignIn.RequireConfirmedPhoneNumber = false;

                opcoes.Password.RequiredLength = 10;
                opcoes.Password.RequireDigit = true;
                opcoes.Password.RequireLowercase = true;
                opcoes.Password.RequireUppercase = false;
                opcoes.Password.RequireNonAlphanumeric = false;

                opcoes.Lockout.MaxFailedAccessAttempts = 5;
                opcoes.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                opcoes.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<FraldaControlDbContext>()
            .AddSignInManager<SignInManagerPersonalizado>()
            .AddErrorDescriber<DescricaoErrosIdentity>()
            .AddDefaultTokenProviders();

        return servicos;
    }
}