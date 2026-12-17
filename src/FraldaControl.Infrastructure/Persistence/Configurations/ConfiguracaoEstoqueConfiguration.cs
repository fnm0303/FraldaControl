using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class ConfiguracaoEstoqueConfiguration : IEntityTypeConfiguration<ConfiguracaoEstoque>
{
    public void Configure(EntityTypeBuilder<ConfiguracaoEstoque> builder)
    {
        builder.ToTable(
            "ConfiguracoesEstoque",
            tabela =>
            {
                tabela.HasCheckConstraint(
                    "CK_ConfiguracoesEstoque_EstoqueMinimo",
                    "\"EstoqueMinimo\" >= 0");
                tabela.HasCheckConstraint(
                    "CK_ConfiguracoesEstoque_EstoqueIdeal",
                    "\"EstoqueIdeal\" >= \"EstoqueMinimo\"");
            });

        builder.HasKey(configuracao => configuracao.Id);

        builder.Property(configuracao => configuracao.Id)
            .ValueGeneratedNever();

        builder.Property(configuracao => configuracao.ProdutoId)
            .IsRequired();

        builder.Property(configuracao => configuracao.EstoqueMinimo)
            .IsRequired();

        builder.Property(configuracao => configuracao.EstoqueIdeal)
            .IsRequired();

        builder.Property(configuracao => configuracao.AtualizadoEm)
            .IsRequired();

        builder.HasIndex(configuracao => configuracao.ProdutoId)
            .IsUnique();

        builder.HasOne<Produto>()
            .WithOne()
            .HasForeignKey<ConfiguracaoEstoque>(configuracao => configuracao.ProdutoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}