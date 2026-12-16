using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class MarcaConfiguration : IEntityTypeConfiguration<Marca>
{
    public void Configure(EntityTypeBuilder<Marca> builder)
    {
        builder.ToTable("Marcas");

        builder.HasKey(marca => marca.Id);

        builder.Property(marca => marca.Nome)
            .IsRequired()
            .HasMaxLength(Marca.TamanhoMaximoNome)
            .UseCollation("NOCASE");

        builder.Property(marca => marca.Ativo)
            .HasDefaultValue(true);

        builder.Property(marca => marca.CriadoEm)
            .IsRequired();

        builder.Property(marca => marca.AtualizadoEm)
            .IsRequired();

        builder.HasIndex(marca => marca.Nome)
            .IsUnique();
    }
}