using ConsilTool.Application.Abstractions;

namespace ConsilTool.Web.Services;

/// <summary>Utilizador do pedido atual, para auditoria e campos "criado por".</summary>
public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public string Nome => http.HttpContext?.User.Identity?.Name ?? "sistema";
}
