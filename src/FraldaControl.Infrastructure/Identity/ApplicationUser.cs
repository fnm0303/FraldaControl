using Microsoft.AspNetCore.Identity;

namespace FraldaControl.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.CreateVersion7();
    }

    public ApplicationUser(string nomeCompleto, string email, DateTimeOffset criadoEm)
        : this()
    {
        NomeCompleto = nomeCompleto;
        UserName = email;
        Email = email;
        CriadoEm = criadoEm;
    }

    public string NomeCompleto { get; set; } = string.Empty;

    public bool Ativo { get; set; } = true;

    public DateTimeOffset CriadoEm { get; set; }
}