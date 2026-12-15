using System.ComponentModel.DataAnnotations;

namespace FraldaControl.Web.ViewModels.Conta;

public class LoginViewModel
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Senha { get; set; } = string.Empty;

    [Display(Name = "Lembrar-me por 30 dias")]
    public bool LembrarMe { get; set; }

    public string? ReturnUrl { get; set; }
}