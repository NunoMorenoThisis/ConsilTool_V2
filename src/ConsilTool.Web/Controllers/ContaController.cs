using ConsilTool.Application.Abstractions;
using ConsilTool.Infrastructure.Identity;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConsilTool.Web.Controllers;

public class ContaController(SignInManager<ApplicationUser> sim, UserManager<ApplicationUser> um, IAuditService audit) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginVm { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(LoginVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var u = await um.FindByNameAsync(m.Utilizador);
        if (u is { Ativo: false })       // utilizador desativado: mensagem genérica
        {
            await audit.RegistarAsync("LoginRecusado", detalhe: "Utilizador desativado", utilizador: m.Utilizador);
            ModelState.AddModelError("", "Utilizador ou palavra-passe inválidos.");
            return View(m);
        }
        // lockoutOnFailure: bloqueio temporário após várias tentativas falhadas
        var r = await sim.PasswordSignInAsync(m.Utilizador, m.Password, isPersistent: false, lockoutOnFailure: true);
        if (r.Succeeded)
        {
            await audit.RegistarAsync("Login", utilizador: m.Utilizador);
            return Url.IsLocalUrl(m.ReturnUrl) ? Redirect(m.ReturnUrl!) : RedirectToAction("Index", "Painel");
        }
        await audit.RegistarAsync(r.IsLockedOut ? "LoginBloqueado" : "LoginFalhado", utilizador: m.Utilizador);
        ModelState.AddModelError("", r.IsLockedOut ? "Conta bloqueada temporariamente por tentativas falhadas. Tente mais tarde." : "Utilizador ou palavra-passe inválidos.");
        return View(m);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await audit.RegistarAsync("Logout");
        await sim.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet] public IActionResult MudarPassword() => View(new MudarPasswordVm());

    [HttpPost]
    public async Task<IActionResult> MudarPassword(MudarPasswordVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var u = await um.GetUserAsync(User);
        if (u is null) return RedirectToAction(nameof(Login));
        var r = await um.ChangePasswordAsync(u, m.Atual, m.Nova);
        if (!r.Succeeded) { foreach (var e in r.Errors) ModelState.AddModelError("", e.Description); return View(m); }
        u.DeveMudarPassword = false;
        await um.UpdateAsync(u);
        await sim.RefreshSignInAsync(u);       // renova o cookie sem a obrigação de mudar
        await audit.RegistarAsync("PasswordAlterada");
        TempData["ok"] = "Palavra-passe alterada.";
        return RedirectToAction("Index", "Painel");
    }

    [AllowAnonymous] public IActionResult AcessoNegado() => View();
}
