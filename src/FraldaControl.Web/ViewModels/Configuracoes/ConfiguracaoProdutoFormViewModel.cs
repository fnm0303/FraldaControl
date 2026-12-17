using System.ComponentModel.DataAnnotations;

namespace FraldaControl.Web.ViewModels.Configuracoes;

public class ConfiguracaoProdutoFormViewModel
{
    public Guid ProdutoId { get; set; }

    public string Descricao { get; set; } = string.Empty;

    public string MarcaNome { get; set; } = string.Empty;

    public string TamanhoDescricao { get; set; } = string.Empty;

    public bool Ativo { get; set; }

    public bool PossuiConfiguracao { get; set; }

    public int EstoqueMinimoPadrao { get; set; }

    public int EstoqueIdealPadrao { get; set; }

    [Required(ErrorMessage = "Informe o estoque mínimo.")]
    [Range(0, int.MaxValue, ErrorMessage = "O estoque mínimo deve ser maior ou igual a zero.")]
    [Display(Name = "Estoque mínimo")]
    public int? EstoqueMinimo { get; set; }

    [Required(ErrorMessage = "Informe o estoque ideal.")]
    [Range(0, int.MaxValue, ErrorMessage = "O estoque ideal deve ser maior ou igual a zero.")]
    [Display(Name = "Estoque ideal")]
    public int? EstoqueIdeal { get; set; }
}