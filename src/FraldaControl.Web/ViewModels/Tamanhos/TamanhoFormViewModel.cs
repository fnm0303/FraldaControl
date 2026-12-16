using System.ComponentModel.DataAnnotations;

using FraldaControl.Domain.Entidades;

namespace FraldaControl.Web.ViewModels.Tamanhos;

public class TamanhoFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe a descrição do tamanho.")]
    [StringLength(Tamanho.TamanhoMaximoDescricao, ErrorMessage = "A descrição do tamanho deve ter no máximo 20 caracteres.")]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = string.Empty;

    [Range(Tamanho.OrdemMinima, int.MaxValue, ErrorMessage = "A ordem deve ser maior que zero.")]
    [Display(Name = "Ordem")]
    public int Ordem { get; set; }
}