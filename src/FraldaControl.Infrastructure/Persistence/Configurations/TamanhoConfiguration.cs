using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class TamanhoConfiguration : IEntityTypeConfiguration<Tamanho>
{
    public void Configure(EntityTypeBuilder<Tamanho> builder)
    {
        builder.ToTable(
            "Tamanhos",
            tabela => tabela.HasCheckConstraint("CK_Tamanhos_Ordem", "\"Ordem\" > 0"));

        builder.HasKey(tamanho => tamanho.Id);

        builder.Property(tamanho => tamanho.Descricao)
            .IsRequired()
            .HasMaxLength(Tamanho.TamanhoMaximoDescricao)
            .UseCollation("NOCASE");

        builder.Property(tamanho => tamanho.Ordem)
            .IsRequired();

        builder.Property(tamanho => tamanho.Ativo)
            .HasDefaultValue(true);

        builder.Property(tamanho => tamanho.CriadoEm)
            .IsRequired();

        builder.Property(tamanho => tamanho.AtualizadoEm)
            .IsRequired();

        builder.HasIndex(tamanho => tamanho.Descricao)
            .IsUnique();

        builder.HasIndex(tamanho => tamanho.Ordem)
            .IsUnique();
    }
}