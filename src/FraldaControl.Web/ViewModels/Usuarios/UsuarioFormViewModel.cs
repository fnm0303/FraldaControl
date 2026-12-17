using System.ComponentModel.DataAnnotations;

using FraldaControl.Domain.Comum;

namespace FraldaControl.Web.ViewModels.Usuarios;

public class UsuarioFormViewModel
{
    [Required(ErrorMessage = "Informe o nome completo.")]
    [StringLength(120, ErrorMessage = "O nome completo deve ter no máximo 120 caracteres.")]
    [Display(Name = "Nome completo")]
    public string NomeCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(100, MinimumLength = 10, ErrorMessage = "A senha deve ter entre 10 e 100 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecione o papel.")]
    [Display(Name = "Papel")]
    public string Papel { get; set; } = Papeis.Usuario;
}