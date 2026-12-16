using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable(
            "Produtos",
            tabela => tabela.HasCheckConstraint(
                "CK_Produtos_UnidadesPorPacote",
                $"\"UnidadesPorPacote\" BETWEEN {Produto.UnidadesPorPacoteMinimo} AND {Produto.UnidadesPorPacoteMaximo}"));

        builder.HasKey(produto => produto.Id);

        builder.Property(produto => produto.Descricao)
            .IsRequired()
            .HasMaxLength(Produto.TamanhoMaximoDescricao)
            .UseCollation("NOCASE");

        builder.Property(produto => produto.UnidadesPorPacote)
            .IsRequired();

        builder.Property(produto => produto.Ativo)
            .HasDefaultValue(true);

        builder.Property(produto => produto.CriadoEm)
            .IsRequired();

        builder.Property(produto => produto.AtualizadoEm)
            .IsRequired();

        builder.HasOne<Marca>()
            .WithMany()
            .HasForeignKey(produto => produto.MarcaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tamanho>()
            .WithMany()
            .HasForeignKey(produto => produto.TamanhoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(produto => produto.MarcaId);

        builder.HasIndex(produto => produto.TamanhoId);

        builder.HasIndex(produto => new { produto.MarcaId, produto.TamanhoId, produto.Descricao })
            .IsUnique();
    }
}