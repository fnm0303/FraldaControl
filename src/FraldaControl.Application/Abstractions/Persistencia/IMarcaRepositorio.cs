using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Application.Abstractions.Persistencia;

public interface IMarcaRepositorio
{
    Task<IReadOnlyList<MarcaDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);

    Task<Marca?> ObterAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteNomeAsync(string nome, Guid? ignorarId = null, CancellationToken cancellationToken = default);

    Task<bool> PossuiProdutosAsync(Guid marcaId, CancellationToken cancellationToken = default);

    void Adicionar(Marca marca);

    void Remover(Marca marca);
}