using ConsilTool.Application.Seguranca;
using ConsilTool.Application.Veiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsilTool.Web.Controllers;

/// <summary>Pesquisa global por matrícula (nunca por VIN): ignora hífenes/espaços/maiúsculas e aceita parciais.</summary>
[Authorize(Policy = "Opcao.Veiculos")]
public class PesquisaController(VeiculoService svc) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Q = q;
        if (string.IsNullOrWhiteSpace(q)) return View(Array.Empty<Domain.Entities.Veiculo>());
        var r = await svc.PesquisarMatriculaAsync(q);
        if (r.Count == 1) return RedirectToAction("Editar", "Veiculos", new { id = r[0].Id });   // uma só: vai direto
        return View(r);
    }
}
