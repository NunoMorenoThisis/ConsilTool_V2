using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Enums;
using ConsilTool.Web.Services;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConsilTool.Web.Controllers;

[Authorize(Policy = "Opcao.Veiculos")]   // bloqueio também no servidor, não só no menu
public class VeiculosController(VeiculoService svc, IEmpWebReader emp, IAuditService audit, IExcelWriter xlsx, IOptions<VeiculoOptions> opts) : Controller
{
    public async Task<IActionResult> Index(string? texto, EstadoVeiculo? estado, OrigemImportacao? origem, bool? importado, string? marca, string? modelo, string? ordem, bool desc = true, int pagina = 1, int? tamanho = null)
    {
        var p = await svc.ListarAsync(new VeiculoFiltro(texto, estado, origem, importado, marca, modelo, ordem, desc), Math.Max(1, pagina), PaginacaoVm.Normalizar(tamanho));
        var (marcas, modelos) = await svc.OpcoesFiltroAsync(marca);
        return View(new VeiculoListaVm { Pagina = p, Texto = texto, Estado = estado, Origem = origem, Importado = importado, Marca = marca, Modelo = modelo, Ordem = ordem, Desc = desc, Marcas = marcas, Modelos = modelos });
    }

    // Exporta para Excel exatamente o que está filtrado (todas as páginas), em fluxo contínuo; fica em auditoria
    [HttpGet]
    public async Task<IActionResult> Exportar(string? texto, EstadoVeiculo? estado, OrigemImportacao? origem, bool? importado, string? marca, string? modelo)
    {
        await audit.RegistarAsync("ExportacaoExcel", detalhe: $"Veículos; texto={texto}; estado={estado}; origem={origem}; importado={importado}; marca={marca}; modelo={modelo}");
        return await ExportacaoVeiculos.EscreverAsync(this, xlsx, svc.StreamAsync(new VeiculoFiltro(texto, estado, origem, importado, marca, modelo)), "veiculos");
    }

    [HttpGet]
    public async Task<IActionResult> Criar() => View("Form", await PrepararAsync(new VeiculoFormVm { TipoImport = null }));

    [HttpPost]
    public async Task<IActionResult> Criar(VeiculoFormVm m)
    {
        if (ModelState.IsValid)
        {
            var r = await svc.CriarAsync(ParaInput(m), OrigemImportacao.Manual);
            if (r.Ok) { TempData["ok"] = "Veículo criado."; return RedirectToAction(nameof(Index)); }
            Copiar(r);
        }
        return View("Form", await PrepararAsync(m));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var v = await svc.ObterAsync(id);
        if (v is null) return NotFound();
        if (v.Estado == EstadoVeiculo.Importado) return RedirectToAction(nameof(Historico), new { id });   // importado: só leitura
        return View("Form", await PrepararAsync(new VeiculoFormVm
        {
            Id = v.Id, Vin = v.Vin, CodMarca = v.CodMarca, CodModelo = v.CodModelo, Km = v.Km, TipoImport = v.TipoImport,
            Matricula = v.Matricula, Observacoes = v.Observacoes, MatriculaAnterior = v.MatriculaAnterior,
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, VeiculoFormVm m)
    {
        if (ModelState.IsValid)
        {
            var r = await svc.AtualizarAsync(id, ParaInput(m));
            if (r.Ok) { TempData["ok"] = "Veículo atualizado."; return RedirectToAction(nameof(Index)); }
            Copiar(r);
        }
        m.Id = id;
        return View("Form", await PrepararAsync(m));
    }

    [HttpPost]
    public async Task<IActionResult> Apagar(int id)
    {
        var r = await svc.ApagarAsync(id);
        TempData[r.Ok ? "ok" : "erro"] = r.Ok ? "Veículo apagado." : string.Join(" ", r.Erros.Values);
        return RedirectToAction(nameof(Index));
    }

    // Histórico: linha do tempo só de leitura
    public async Task<IActionResult> Historico(int id)
    {
        var v = await svc.ObterAsync(id);
        if (v is null) return NotFound();
        ViewBag.Veiculo = v;
        return View(await audit.HistoricoAsync(id));
    }

    // Modelos de uma marca (cascata no formulário)
    [HttpGet]
    public async Task<IActionResult> Modelos(string marca) => Json(await emp.ListarModelosAsync(marca));

    private VeiculoInput ParaInput(VeiculoFormVm m) => new()
    {
        Vin = m.Vin, CodMarca = m.CodMarca, CodModelo = m.CodModelo, Km = m.Km, TipoImport = m.TipoImport, Matricula = m.Matricula, Observacoes = m.Observacoes,
    };

    // Erros do serviço (por campo) passam para o ModelState
    private void Copiar(Resultado r) { foreach (var (campo, msg) in r.Erros) ModelState.AddModelError(campo, msg); }

    private async Task<VeiculoFormVm> PrepararAsync(VeiculoFormVm m)
    {
        m.Marcas = await emp.ListarMarcasAsync();
        m.Modelos = string.IsNullOrEmpty(m.CodMarca) ? [] : await emp.ListarModelosAsync(m.CodMarca);
        m.Tipos = opts.Value.TiposImport;
        m.ObservacoesMax = opts.Value.ObservacoesMaxLength;
        return m;
    }
}
