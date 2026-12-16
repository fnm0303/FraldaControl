namespace FraldaControl.Web.ViewModels.Produtos;

public class ProdutoDetalhesViewModel
{
    public Guid Id { get; init; }

    public string Descricao { get; init; } = string.Empty;

    public string MarcaNome { get; init; } = string.Empty;

    public string TamanhoDescricao { get; init; } = string.Empty;

    public int UnidadesPorPacote { get; init; }

    public bool Ativo { get; init; }
}