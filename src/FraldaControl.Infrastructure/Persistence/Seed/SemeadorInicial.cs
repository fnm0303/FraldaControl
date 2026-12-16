using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FraldaControl.Infrastructure.Persistence.Seed;

public static class SemeadorInicial
{
    private static readonly (string Descricao, int Ordem)[] TamanhosPadrao =
    [
        ("RN", 1),
        ("P", 2),
        ("M", 3),
        ("G", 4),
        ("XG", 5)
    ];

    public static async Task SemearAsync(
        IServiceProvider servicos,
        IConfiguration configuracao,
        TimeProvider relogio,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var provedor = escopo.ServiceProvider;
        var banco = provedor.GetRequiredService<FraldaControlDbContext>();
        var gerenciadorPapeis = provedor.GetRequiredService<RoleManager<ApplicationRole>>();
        var gerenciadorUsuarios = provedor.GetRequiredService<UserManager<ApplicationUser>>();

        await SemearTamanhosAsync(banco, logger, cancellationToken);
        await SemearConfiguracaoGlobalAsync(banco, logger, cancellationToken);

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

    private static async Task SemearTamanhosAsync(
        FraldaControlDbContext banco,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var existentes = await banco.Tamanhos
            .Select(tamanho => new { tamanho.Descricao, tamanho.Ordem })
            .ToListAsync(cancellationToken);

        var descricoes = existentes.Select(tamanho => tamanho.Descricao).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ordens = existentes.Select(tamanho => tamanho.Ordem).ToHashSet();
        var adicionados = 0;

        foreach (var (descricao, ordem) in TamanhosPadrao)
        {
            if (descricoes.Contains(descricao))
            {
                continue;
            }

            if (ordens.Contains(ordem))
            {
                logger.LogWarning(
                    "Seed: a ordem {Ordem} já está ocupada por outro tamanho; o tamanho padrão '{Descricao}' não foi criado.",
                    ordem,
                    descricao);
                continue;
            }

            banco.Tamanhos.Add(new Tamanho(descricao, ordem));
            descricoes.Add(descricao);
            ordens.Add(ordem);
            adicionados++;
        }

        if (adicionados > 0)
        {
            await banco.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seed: {Quantidade} tamanho(s) padrão criado(s).", adicionados);
        }
    }

    private static async Task SemearConfiguracaoGlobalAsync(
        FraldaControlDbContext banco,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var existe = await banco.ConfiguracoesGlobais
            .AnyAsync(configuracao => configuracao.Id == ConfiguracaoGlobal.IdFixo, cancellationToken);

        if (existe)
        {
            return;
        }

        banco.ConfiguracoesGlobais.Add(new ConfiguracaoGlobal());
        await banco.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: configuração global de estoque criada com os padrões 20/50.");
    }

    private static string DescreverErros(IdentityResult resultado)
    {
        return string.Join(" ", resultado.Errors.Select(erro => erro.Description));
    }
}