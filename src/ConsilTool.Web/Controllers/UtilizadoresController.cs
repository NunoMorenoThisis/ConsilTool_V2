using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Seguranca;
using ConsilTool.Infrastructure.Identity;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Web.Controllers;

/// <summary>Menu Ferramentas → gestão de utilizadores. Só o Administrador.</summary>
[Authorize(Policy = "Opcao.Ferramentas")]
public class UtilizadoresController(UserManager<ApplicationUser> um, IAuditService audit) : Controller
{
    public async Task<IActionResult> Index()
    {
        var lista = new List<UtilizadorLinha>();
        foreach (var u in await um.Users.OrderBy(u => u.UserName).ToListAsync())
            lista.Add(new UtilizadorLinha
            {
                Id = u.Id, UserName = u.UserName!, Nome = u.Nome, Ativo = u.Ativo,
                Perfil = (await um.GetRolesAsync(u)).FirstOrDefault() ?? "—", Bloqueado = await um.IsLockedOutAsync(u) && u.Ativo,
            });
        return View(lista);
    }

    [HttpGet] public IActionResult Criar() => View("Form", new UtilizadorVm());

    [HttpPost]
    public async Task<IActionResult> Criar(UtilizadorVm m)
    {
        if (string.IsNullOrEmpty(m.Password)) ModelState.AddModelError(nameof(m.Password), "Indique a palavra-passe inicial.");
        if (!Perfis.Todos.Contains(m.Perfil)) ModelState.AddModelError(nameof(m.Perfil), "Perfil inválido.");
        if (!ModelState.IsValid) return View("Form", m);
        var u = new ApplicationUser { UserName = m.UserName, Nome = m.Nome, Ativo = true, DeveMudarPassword = true };
        var r = await um.CreateAsync(u, m.Password!);
        if (!r.Succeeded) { foreach (var e in r.Errors) ModelState.AddModelError("", e.Description); return View("Form", m); }
        await um.AddToRoleAsync(u, m.Perfil);
        await audit.RegistarAsync("UtilizadorCriado", detalhe: $"{m.UserName} ({m.Perfil})");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(string id)
    {
        var u = await um.FindByIdAsync(id);
        if (u is null) return NotFound();
        return View("Form", new UtilizadorVm { Id = u.Id, UserName = u.UserName!, Nome = u.Nome, Ativo = u.Ativo, Perfil = (await um.GetRolesAsync(u)).FirstOrDefault() ?? "" });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(string id, UtilizadorVm m)
    {
        ModelState.Remove(nameof(m.Password));
        if (!Perfis.Todos.Contains(m.Perfil)) ModelState.AddModelError(nameof(m.Perfil), "Perfil inválido.");
        if (!ModelState.IsValid) return View("Form", m);
        var u = await um.FindByIdAsync(id);
        if (u is null) return NotFound();
        var antigo = (await um.GetRolesAsync(u)).FirstOrDefault();
        if (antigo == Perfis.Administrador && m.Perfil != antigo && await UltimoAdminAsync(u)) { ModelState.AddModelError("", "Não pode retirar o perfil ao último administrador ativo."); return View("Form", m); }
        u.Nome = m.Nome;
        await um.UpdateAsync(u);
        if (antigo != m.Perfil)
        {
            if (antigo is not null) await um.RemoveFromRoleAsync(u, antigo);
            await um.AddToRoleAsync(u, m.Perfil);                 // exatamente um perfil
            await um.UpdateSecurityStampAsync(u);
            await audit.RegistarAsync("PerfilAlterado", detalhe: $"{u.UserName}: {antigo} → {m.Perfil}");
        }
        await audit.RegistarAsync("UtilizadorEditado", detalhe: u.UserName);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Estado(string id, bool ativar)
    {
        var u = await um.FindByIdAsync(id);
        if (u is null) return NotFound();
        if (!ativar && (u.UserName == User.Identity?.Name || await UltimoAdminAsync(u))) { TempData["erro"] = "Não pode desativar o próprio utilizador nem o último administrador."; return RedirectToAction(nameof(Index)); }
        u.Ativo = ativar;
        await um.UpdateAsync(u);
        await um.SetLockoutEndDateAsync(u, ativar ? null : DateTimeOffset.MaxValue);
        await um.UpdateSecurityStampAsync(u);                     // termina sessões abertas
        await audit.RegistarAsync(ativar ? "UtilizadorAtivado" : "UtilizadorDesativado", detalhe: u.UserName);
        return RedirectToAction(nameof(Index));
    }

    // Alterar a palavra-passe de outro utilizador (formulário com campos de palavra-passe)
    [HttpGet]
    public async Task<IActionResult> Repor(string id)
    {
        var u = await um.FindByIdAsync(id);
        return u is null ? NotFound() : View(new ReporPasswordVm { Id = u.Id, UserName = u.UserName! });
    }

    [HttpPost]
    public async Task<IActionResult> Repor(string id, ReporPasswordVm m)
    {
        var u = await um.FindByIdAsync(id);
        if (u is null) return NotFound();
        m.Id = u.Id; m.UserName = u.UserName!;
        if (!ModelState.IsValid) return View(m);
        var token = await um.GeneratePasswordResetTokenAsync(u);
        var r = await um.ResetPasswordAsync(u, token, m.NovaPassword!);          // aplica a política de palavras-passe
        if (!r.Succeeded) { foreach (var e in r.Errors) ModelState.AddModelError("", e.Description); return View(m); }
        u.DeveMudarPassword = m.ObrigarMudar;
        await um.UpdateAsync(u);
        await um.ResetAccessFailedCountAsync(u);                                 // desbloqueia tentativas falhadas
        await audit.RegistarAsync("PasswordAlteradaPorAdmin", detalhe: $"{u.UserName} (obrigar mudança: {m.ObrigarMudar})");   // nunca regista a palavra-passe
        TempData["ok"] = $"Palavra-passe de {u.UserName} alterada.";
        return RedirectToAction(nameof(Index));
    }

    // Garante que fica sempre pelo menos um administrador ativo
    private async Task<bool> UltimoAdminAsync(ApplicationUser u)
    {
        if (!await um.IsInRoleAsync(u, Perfis.Administrador)) return false;
        var admins = await um.GetUsersInRoleAsync(Perfis.Administrador);
        return admins.Count(a => a.Ativo && a.Id != u.Id) == 0;
    }
}
