using Microsoft.AspNetCore.Identity;

namespace ConsilTool.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string Nome { get; set; } = "";
    public bool Ativo { get; set; } = true;                 // desativar em vez de apagar
    public bool DeveMudarPassword { get; set; } = true;     // primeiro login e após reposição por administrador
}
