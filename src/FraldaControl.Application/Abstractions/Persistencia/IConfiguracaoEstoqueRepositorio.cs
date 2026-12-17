using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IConfiguracaoEstoqueRepositorio
{
    Task<ConfiguracaoEstoque?> ObterAsync(Guid produtoId, CancellationToken cancellationToken = default);

    Task<bool> ExisteParaProdutoAsync(Guid produtoId, CancellationToken cancellationToken = default);

    void Adicionar(ConfiguracaoEstoque configuracao);

    void Remover(ConfiguracaoEstoque configuracao);
}