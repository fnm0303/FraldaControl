using Microsoft.AspNetCore.Identity;

namespace FraldaControl.Infrastructure.Identity;

public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
        Id = Guid.CreateVersion7();
    }

    public ApplicationRole(string nome)
        : this()
    {
        Name = nome;
    }
}