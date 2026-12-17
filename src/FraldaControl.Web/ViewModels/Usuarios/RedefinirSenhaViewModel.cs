using System.ComponentModel.DataAnnotations;

namespace FraldaControl.Web.ViewModels.Usuarios;

public class RedefinirSenhaViewModel
{
    public Guid UsuarioId { get; set; }

    public string NomeCompleto { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a nova senha.")]
    [StringLength(100, MinimumLength = 10, ErrorMessage = "A nova senha deve ter entre 10 e 100 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nova senha")]
    public string NovaSenha { get; set; } = string.Empty;
}