using System.ComponentModel.DataAnnotations;

using FraldaControl.Application.DTOs;

namespace FraldaControl.Web.ViewModels.Configuracoes;

public class ConfiguracoesViewModel
{
    [Range(0, int.MaxValue, ErrorMessage = "O estoque mínimo padrão deve ser maior ou igual a zero.")]
    [Display(Name = "Estoque mínimo padrão")]
    public int EstoqueMinimoPadrao { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "O estoque ideal padrão deve ser maior ou igual a zero.")]
    [Display(Name = "Estoque ideal padrão")]
    public int EstoqueIdealPadrao { get; set; }

    public IReadOnlyList<ConfiguracaoProdutoDto> Produtos { get; set; } = [];
}