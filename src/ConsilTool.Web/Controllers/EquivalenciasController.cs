using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Equivalencias;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsilTool.Web.Controllers;

/// <summary>Menu Equivalências de modelos: ver, pesquisar, alterar e apagar (Administrador e Gestor de Veículos).</summary>
[Authorize(Policy = "Opcao.Equivalencias")]
public class EquivalenciasController(EquivalenciaService svc, IEmpWebReader emp) : Controller
{
    public async Task<IActionResult> Index(string? texto, int pagina = 1)
        => View(new EquivalenciasVm { Texto = texto, Pagina = await svc.ListarAsync(texto, Math.Max(1, pagina), 50) });

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var e = await svc.ObterAsync(id);
        if (e is null) return NotFound();
        return View(new EquivalenciaEditarVm { Id = e.Id, CodMarca = e.CodMarca, TextoOrigem = e.TextoOrigem, CodModelo = e.CodModelo, Modelos = await emp.ListarModelosAsync(e.CodMarca) });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, string codModelo)
    {
        var r = await svc.AlterarModeloAsync(id, codModelo);
        if (r.Ok) { TempData["ok"] = "Equivalência alterada."; return RedirectToAction(nameof(Index)); }
        TempData["erro"] = string.Join(" ", r.Erros.Values);
        return RedirectToAction(nameof(Editar), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Apagar(int id)
    {
        var r = await svc.ApagarAsync(id);
        TempData[r.Ok ? "ok" : "erro"] = r.Ok ? "Equivalência apagada. Deixa de ser usada nas próximas importações." : string.Join(" ", r.Erros.Values);
        return RedirectToAction(nameof(Index));
    }
}
