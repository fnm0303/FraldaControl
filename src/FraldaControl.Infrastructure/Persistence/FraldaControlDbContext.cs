using FraldaControl.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence;

public class FraldaControlDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public FraldaControlDbContext(DbContextOptions<FraldaControlDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(FraldaControlDbContext).Assembly);
    }
}