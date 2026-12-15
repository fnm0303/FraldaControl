using FraldaControl.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(usuario => usuario.NomeCompleto)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(usuario => usuario.Ativo)
            .HasDefaultValue(true);

        builder.Property(usuario => usuario.CriadoEm)
            .IsRequired();

        builder.HasIndex(usuario => usuario.NormalizedEmail)
            .IsUnique();
    }
}