using FraldaControl.Domain.Entidades;
using FraldaControl.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class MovimentacaoEstoqueConfiguration : IEntityTypeConfiguration<MovimentacaoEstoque>
{
    public void Configure(EntityTypeBuilder<MovimentacaoEstoque> builder)
    {
        builder.ToTable(
            "MovimentacoesEstoque",
            tabela =>
            {
                tabela.HasCheckConstraint(
                    "CK_MovimentacoesEstoque_Quantidade",
                    "\"Quantidade\" > 0");
                tabela.HasCheckConstraint(
                    "CK_MovimentacoesEstoque_QuantidadeUnidades",
                    "\"QuantidadeUnidades\" > 0");
                tabela.HasCheckConstraint(
                    "CK_MovimentacoesEstoque_ValorCentavos",
                    "\"ValorCentavos\" IS NULL OR \"ValorCentavos\" >= 0");
            });

        builder.HasKey(movimentacao => movimentacao.Id);

        builder.Property(movimentacao => movimentacao.ProdutoId)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.Tipo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.Embalagem)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.Quantidade)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.QuantidadeUnidades)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.DataHora)
            .HasConversion(
                dataHora => dataHora.ToUniversalTime().UtcDateTime,
                dataHora => new DateTimeOffset(DateTime.SpecifyKind(dataHora, DateTimeKind.Utc), TimeSpan.Zero))
            .IsRequired();

        builder.Property(movimentacao => movimentacao.ValorCentavos);

        builder.Property(movimentacao => movimentacao.Motivo)
            .HasMaxLength(MovimentacaoEstoque.TamanhoMaximoMotivo);

        builder.Property(movimentacao => movimentacao.RegistradoPorUsuarioId)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.CriadoEm)
            .IsRequired();

        builder.Property(movimentacao => movimentacao.AtualizadoEm)
            .IsRequired();

        builder.HasOne<Produto>()
            .WithMany()
            .HasForeignKey(movimentacao => movimentacao.ProdutoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(movimentacao => movimentacao.RegistradoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(movimentacao => new { movimentacao.ProdutoId, movimentacao.DataHora });

        builder.HasIndex(movimentacao => movimentacao.DataHora);

        builder.HasIndex(movimentacao => movimentacao.Tipo);

        builder.HasIndex(movimentacao => movimentacao.RegistradoPorUsuarioId);
    }
}