using FraldaControl.Application.DTOs;

namespace FraldaControl.Web.ViewModels.Produtos;

public class ProdutoListaViewModel
{
    public IReadOnlyList<ProdutoDto> Produtos { get; init; } = [];

    public IReadOnlyList<MarcaDto> Marcas { get; init; } = [];

    public IReadOnlyList<TamanhoDto> Tamanhos { get; init; } = [];

    public Guid? MarcaId { get; init; }

    public Guid? TamanhoId { get; init; }

    public bool? Ativo { get; init; }

    public bool TemFiltro => MarcaId is not null || TamanhoId is not null || Ativo is not null;
}