using FraldaControl.Application.Abstractions.Persistencia;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class UnidadeDeTrabalho : IUnidadeDeTrabalho
{
    private readonly FraldaControlDbContext _banco;

    public UnidadeDeTrabalho(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        return _banco.SaveChangesAsync(cancellationToken);
    }
}