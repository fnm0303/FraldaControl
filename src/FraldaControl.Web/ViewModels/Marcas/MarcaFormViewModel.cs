using System.ComponentModel.DataAnnotations;

using FraldaControl.Domain.Entidades;

namespace FraldaControl.Web.ViewModels.Marcas;

public class MarcaFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe o nome da marca.")]
    [StringLength(Marca.TamanhoMaximoNome, ErrorMessage = "O nome da marca deve ter no máximo 80 caracteres.")]
    [Display(Name = "Nome")]
    public string Nome { get; set; } = string.Empty;
}