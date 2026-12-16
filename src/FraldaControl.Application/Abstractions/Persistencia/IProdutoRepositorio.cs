using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IProdutoRepositorio
{
    Task<IReadOnlyList<ProdutoDto>> ListarAsync(FiltroProdutos filtro, CancellationToken cancellationToken = default);

    Task<Produto?> ObterAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteAsync(
        Guid marcaId,
        Guid tamanhoId,
        string descricao,
        Guid? ignorarId = null,
        CancellationToken cancellationToken = default);

    void Adicionar(Produto produto);

    void Remover(Produto produto);
}