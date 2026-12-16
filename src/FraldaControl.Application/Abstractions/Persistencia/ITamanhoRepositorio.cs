using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface ITamanhoRepositorio
{
    Task<IReadOnlyList<TamanhoDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);

    Task<Tamanho?> ObterAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteDescricaoAsync(
        string descricao,
        Guid? ignorarId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExisteOrdemAsync(int ordem, Guid? ignorarId = null, CancellationToken cancellationToken = default);

    Task<bool> PossuiProdutosAsync(Guid tamanhoId, CancellationToken cancellationToken = default);

    void Adicionar(Tamanho tamanho);

    void Remover(Tamanho tamanho);
}