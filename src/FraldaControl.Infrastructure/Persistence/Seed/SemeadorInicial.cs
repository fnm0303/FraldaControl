using FraldaControl.Domain.Comum;
using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.Persistence.Seed;

public static class SemeadorInicial
{
    public static async Task SemearAsync(IServiceProvider servicos, IConfiguration configuracao, TimeProvider relogio, ILogger logger)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var provedor = escopo.ServiceProvider;
        var gerenciadorPapeis = provedor.GetRequiredService<RoleManager<ApplicationRole>>();
        var gerenciadorUsuarios = provedor.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var papel in new[] { Papeis.Admin, Papeis.Usuario })
        {
            if (await gerenciadorPapeis.RoleExistsAsync(papel))
            {
                continue;
            }

            var criacao = await gerenciadorPapeis.CreateAsync(new ApplicationRole(papel));
            if (!criacao.Succeeded)
            {
                throw new InvalidOperationException($"Falha ao criar o papel '{papel}': {DescreverErros(criacao)}");
            }
        }

        var administradores = await gerenciadorUsuarios.GetUsersInRoleAsync(Papeis.Admin);
        if (administradores.Count > 0)
        {
            logger.LogInformation("Seed: já existe usuário com o papel {Papel}. Nada a fazer.", Papeis.Admin);
            return;
        }

        var email = configuracao["Seed:AdminEmail"]?.Trim();
        var senha = configuracao["Seed:AdminPassword"];
        var nomeCompleto = configuracao["Seed:AdminNomeCompleto"]?.Trim() ?? "Administrador";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            throw new InvalidOperationException(
                "Nenhum usuário com o papel 'Admin' foi encontrado e as credenciais de seed não estão configuradas."
                + Environment.NewLine
                + "Configure-as com:"
                + Environment.NewLine
                + "  dotnet user-secrets set \"Seed:AdminEmail\" \"admin@exemplo.com\" --project src/FraldaControl.Web"
                + Environment.NewLine
                + "  dotnet user-secrets set \"Seed:AdminPassword\" \"<senha com 10+ caracteres, letras e números>\" --project src/FraldaControl.Web");
        }

        var usuario = new ApplicationUser(nomeCompleto, email, relogio.GetUtcNow());

        var criado = await gerenciadorUsuarios.CreateAsync(usuario, senha);
        if (!criado.Succeeded)
        {
            throw new InvalidOperationException($"Não foi possível criar o Admin inicial: {DescreverErros(criado)}");
        }

        var papelAdicionado = await gerenciadorUsuarios.AddToRoleAsync(usuario, Papeis.Admin);
        if (!papelAdicionado.Succeeded)
        {
            throw new InvalidOperationException($"Não foi possível atribuir o papel 'Admin' ao usuário inicial: {DescreverErros(papelAdicionado)}");
        }

        logger.LogInformation("Seed: Admin inicial {Email} criado.", usuario.Email);
    }

    private static string DescreverErros(IdentityResult resultado)
    {
        return string.Join(" ", resultado.Errors.Select(erro => erro.Description));
    }
}