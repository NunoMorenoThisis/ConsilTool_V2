using ConsilTool.Web.Services;

namespace ConsilTool.Web.Middleware;

/// <summary>Enquanto a palavra-passe não for mudada (1.º login ou reposição), só deixa aceder à página de mudança e ao logout.</summary>
public class ForcePasswordChangeMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext ctx)
    {
        if (ctx.User.Identity?.IsAuthenticated == true && ctx.User.HasClaim(AppClaimsFactory.DeveMudarPassword, "1"))
        {
            var p = ctx.Request.Path;
            var livre = p.StartsWithSegments("/Conta/MudarPassword", StringComparison.OrdinalIgnoreCase)
                     || p.StartsWithSegments("/Conta/Logout", StringComparison.OrdinalIgnoreCase)
                     || p.StartsWithSegments("/css") || p.StartsWithSegments("/js") || p.StartsWithSegments("/lib") || p.StartsWithSegments("/fonts");
            if (!livre) { ctx.Response.Redirect(ctx.Request.PathBase + "/Conta/MudarPassword"); return; }   // PathBase: a app pode estar numa sub-aplicação do IIS (ex.: /ConsilTool)
        }
        await next(ctx);
    }
}
