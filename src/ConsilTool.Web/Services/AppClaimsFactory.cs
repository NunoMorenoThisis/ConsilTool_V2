using System.Security.Claims;
using ConsilTool.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ConsilTool.Web.Services;

/// <summary>Acrescenta ao cookie o nome e a obrigação de mudar a palavra-passe (evita ir à BD em cada pedido).</summary>
public class AppClaimsFactory(UserManager<ApplicationUser> um, RoleManager<IdentityRole> rm, IOptions<IdentityOptions> o)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(um, rm, o)
{
    public const string DeveMudarPassword = "deve_mudar_password";
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        id.AddClaim(new Claim("nome", user.Nome));
        id.AddClaim(new Claim(DeveMudarPassword, user.DeveMudarPassword ? "1" : "0"));
        return id;
    }
}
