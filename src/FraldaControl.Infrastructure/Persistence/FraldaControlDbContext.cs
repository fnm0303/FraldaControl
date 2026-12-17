using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence;

public class FraldaControlDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    private readonly TimeProvider _relogio;

    public FraldaControlDbContext(DbContextOptions<FraldaControlDbContext> options, TimeProvider? relogio = null)
        : base(options)
    {
        _relogio = relogio ?? TimeProvider.System;
    }

    public DbSet<Marca> Marcas => Set<Marca>();

    public DbSet<Tamanho> Tamanhos => Set<Tamanho>();

    public DbSet<Produto> Produtos => Set<Produto>();

    public DbSet<MovimentacaoEstoque> MovimentacoesEstoque => Set<MovimentacaoEstoque>();

    public DbSet<ConfiguracaoGlobal> ConfiguracoesGlobais => Set<ConfiguracaoGlobal>();

    public DbSet<ConfiguracaoEstoque> ConfiguracoesEstoque => Set<ConfiguracaoEstoque>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(FraldaControlDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AplicarAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AplicarAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void AplicarAuditoria()
    {
        var agora = _relogio.GetUtcNow();

        foreach (var entrada in ChangeTracker.Entries<IEntidadeAuditavel>())
        {
            if (entrada.State == EntityState.Added)
            {
                entrada.Property(entidade => entidade.CriadoEm).CurrentValue = agora;
                entrada.Property(entidade => entidade.AtualizadoEm).CurrentValue = agora;
            }
            else if (entrada.State == EntityState.Modified)
            {
                entrada.Property(entidade => entidade.AtualizadoEm).CurrentValue = agora;
            }
        }

        foreach (var entrada in ChangeTracker.Entries<IEntidadeAtualizavel>())
        {
            if (entrada.State is EntityState.Added or EntityState.Modified)
            {
                entrada.Property(entidade => entidade.AtualizadoEm).CurrentValue = agora;
            }
        }
    }
}