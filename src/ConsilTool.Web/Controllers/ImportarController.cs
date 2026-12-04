using ConsilTool.Application.Importacao;
using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Application.Veiculos;
using ConsilTool.Web.Services;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConsilTool.Web.Controllers;

/// <summary>Menu Importar: manual (formulário de Veículos), ficheiros (Excel e PDF) e texto. Tudo vai para staging.</summary>
[Authorize(Policy = "Opcao.Importar")]
public class ImportarController(FicheirosImportacaoService ficheiros, IOptions<ImportacaoOptions> imp, IOptions<VeiculoOptions> vo) : Controller
{
    private ImportarVm Vm(string? texto = null, string? erro = null) => new()
    {
        Tipos = vo.Value.TiposImport, MaxFiles = imp.Value.MaxFiles, MaxFileSizeMb = imp.Value.MaxFileSizeMb, Extensoes = imp.Value.Extensoes, Texto = texto, Erro = erro,
    };

    [HttpGet] public IActionResult Index() => View(Vm());

    [HttpPost]
    public async Task<IActionResult> Ficheiros(List<IFormFile> ficheirosEnviados, string? tipoLote, CancellationToken ct)
    {
        try { return View("Resultado", new ImportacaoResultadoVm { Resumos = await ficheiros.ProcessarAsync(ficheirosEnviados, tipoLote, ct) }); }
        catch (ImportacaoException ex) { return View("Index", Vm(erro: ex.Message)); }
    }

    [HttpPost]
    public async Task<IActionResult> Texto(string? texto, string? tipoLote, CancellationToken ct)
    {
        try { return View("Resultado", new ImportacaoResultadoVm { Resumos = [await ficheiros.ProcessarTextoAsync(texto, tipoLote, ct)] }); }
        catch (ImportacaoException ex) { return View("Index", Vm(texto, ex.Message)); }
    }
}
