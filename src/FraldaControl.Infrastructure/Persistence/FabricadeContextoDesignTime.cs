using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FraldaControl.Infrastructure.Persistence;

/// <summary>
/// Usada apenas pelas ferramentas de linha de comando do EF Core. Evita que a
/// inicialização da aplicação (migrations e seed) rode durante comandos como
/// <c>dotnet ef migrations add</c>.
/// </summary>
public class FabricadeContextoDesignTime : IDesignTimeDbContextFactory<FraldaControlDbContext>
{
    public FraldaControlDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FraldaControlDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        return new FraldaControlDbContext(options);
    }
}