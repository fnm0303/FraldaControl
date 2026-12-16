using FraldaControl.Domain.Entidades;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FraldaControl.Infrastructure.Persistence.Configurations;

public class ConfiguracaoGlobalConfiguration : IEntityTypeConfiguration<ConfiguracaoGlobal>
{
    public void Configure(EntityTypeBuilder<ConfiguracaoGlobal> builder)
    {
        builder.ToTable(
            "ConfiguracoesGlobais",
            tabela =>
            {
                tabela.HasCheckConstraint(
                    "CK_ConfiguracoesGlobais_EstoqueMinimoPadrao",
                    "\"EstoqueMinimoPadrao\" >= 0");
                tabela.HasCheckConstraint(
                    "CK_ConfiguracoesGlobais_EstoqueIdealPadrao",
                    "\"EstoqueIdealPadrao\" >= \"EstoqueMinimoPadrao\"");
            });

        builder.HasKey(configuracao => configuracao.Id);

        builder.Property(configuracao => configuracao.Id)
            .ValueGeneratedNever();

        builder.Property(configuracao => configuracao.EstoqueMinimoPadrao)
            .IsRequired();

        builder.Property(configuracao => configuracao.EstoqueIdealPadrao)
            .IsRequired();

        builder.Property(configuracao => configuracao.AtualizadoEm)
            .IsRequired();
    }
}