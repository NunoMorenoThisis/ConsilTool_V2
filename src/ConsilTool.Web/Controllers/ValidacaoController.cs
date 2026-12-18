using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Equivalencias;
using ConsilTool.Application.Faturacao;
using ConsilTool.Application.Options;
using ConsilTool.Application.Validacao;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Enums;
using ConsilTool.Web.Services;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConsilTool.Web.Controllers;

/// <summary>Ecrã de validação: comparação, resolução de marca/modelo, seleção, rejeição e importação final.</summary>
[Authorize(Policy = "Opcao.Veiculos")]
public class ValidacaoController(VeiculoService veiculos, ValidacaoService validacao, ResolucaoService resolucao, EnvioFaturacaoService envio,
    IImportacaoErroRepository erros, IEmpWebReader emp, IExcelWriter xlsx, IAuditService audit, IOptions<VeiculoOptions> vo) : Controller
{
    public async Task<IActionResult> Index(EscopoValidacao escopo = EscopoValidacao.PorImportar, string? texto = null, string? lote = null, bool? comErro = null, int pagina = 1, int? tamanho = null)
    {
        var c = await veiculos.ContagensAsync();
        int N(EstadoVeiculo e) => c.GetValueOrDefault(e);
        return View(new ValidacaoVm
        {
            Pagina = await veiculos.ListarValidacaoAsync(new ValidacaoFiltro(escopo, texto, lote, comErro), Math.Max(1, pagina), PaginacaoVm.Normalizar(tamanho)),
            Escopo = escopo, Texto = texto, Lote = lote, ComErro = comErro,
            PorImportar = N(EstadoVeiculo.PorValidar) + N(EstadoVeiculo.Validado) + N(EstadoVeiculo.ComErro),
            Importados = N(EstadoVeiculo.Importado), Rejeitados = N(EstadoVeiculo.Rejeitado),
            SelecionadosValidos = await envio.ContarPendentesAsync(),
            Tipos = (await emp.ListarTiposProcessoAsync()).Select(t => t.Abreviatura.Trim()).OrderBy(t => t).ToArray(),
        });
    }

    // Botão Validar: volta a verificar todos os veículos por importar
    [HttpPost]
    public async Task<IActionResult> Validar()
    {
        var r = await validacao.ValidarTodosAsync();
        TempData["ok"] = r.Total == 0 ? "Não há veículos por importar." : $"Validação concluída: {r.Validos} válidos, {r.ComErro} com erro.";
        return RedirectToAction(nameof(Index));
    }

    // Botão Validar selecionados: só as linhas marcadas na coluna "Validar"
    [HttpPost]
    public async Task<IActionResult> ValidarSelecionados([FromBody] IdsPedido p)
    {
        var r = await validacao.ValidarSelecionadosAsync(p.Ids);
        TempData["ok"] = r.Total == 0 ? "Nenhum veículo selecionado para validar." : $"Validação concluída ({r.Total} selecionados): {r.Validos} válidos, {r.ComErro} com erro.";
        return Json(new { ok = true });
    }

    // Botão "Abrir novo processo" numa viatura que já existe na faturação
    public record IdPedido(int Id);
    [HttpPost]
    public async Task<IActionResult> ConfirmarNovoProcesso([FromBody] IdPedido p)
    {
        var r = await validacao.ConfirmarNovoProcessoAsync(p.Id);
        return Json(new { ok = r.Ok, erro = string.Join(" ", r.Erros.Values) });
    }

    public record IdsPedido(int[] Ids, bool Selecionar = true);

    // Checkbox "para importar" (linha ou cabeçalho = todos os visíveis)
    [HttpPost] public async Task<IActionResult> Selecionar([FromBody] IdsPedido p) => Json(new { alterados = await validacao.DefinirSelecaoAsync(p.Ids, p.Selecionar), pendentes = await envio.ContarPendentesAsync() });
    [HttpPost] public async Task<IActionResult> Rejeitar([FromBody] IdsPedido p) => Json(new { alterados = await validacao.RejeitarAsync(p.Ids) });
    [HttpPost] public async Task<IActionResult> Repor([FromBody] IdsPedido p) => Json(new { alterados = await validacao.ReporAsync(p.Ids) });

    public record CampoPedido(int Id, string Campo, string? Valor);
    [HttpPost]
    public async Task<IActionResult> EditarCampo([FromBody] CampoPedido p)
    {
        var r = await veiculos.EditarCampoAsync(p.Id, p.Campo, p.Valor);
        return Json(new { ok = r.Ok, erro = string.Join(" ", r.Erros.Values) });
    }

    public record MarcaPedido(int Id, string CodMarca);
    public record ModeloPedido(int Id, string CodModelo, bool Memorizar);

    [HttpPost]
    public async Task<IActionResult> EscolherMarca([FromBody] MarcaPedido p)
    {
        var r = await resolucao.EscolherMarcaAsync(p.Id, p.CodMarca);
        return Json(new { ok = r.Ok, erro = string.Join(" ", r.Erros.Values) });
    }

    [HttpPost]
    public async Task<IActionResult> EscolherModelo([FromBody] ModeloPedido p)
    {
        var (r, aplicadas) = await resolucao.EscolherModeloAsync(p.Id, p.CodModelo, p.Memorizar);
        return Json(new { ok = r.Ok, erro = string.Join(" ", r.Erros.Values), aplicadas });
    }

    [HttpGet] public async Task<IActionResult> Propostas(int id) => Json(await resolucao.PropostasAsync(id));
    [HttpGet] public async Task<IActionResult> Marcas() => Json(await emp.ListarMarcasAsync());

    // Importar para a base de dados: só os selecionados e validados; confirmação feita no cliente
    [HttpPost]
    public async Task<IActionResult> Importar()
    {
        var r = await envio.ImportarSelecionadosAsync();
        return RedirectToAction(nameof(Resultado), new { id = r.ExecucaoId, importados = r.Importados });
    }

    // Ecrã de resultado: o que foi importado e a lista de erros (VIN, marca, modelo, mensagem)
    public async Task<IActionResult> Resultado(Guid id, int importados)
        => View(new ResultadoImportacaoVm { ExecucaoId = id, Importados = importados, Erros = await erros.DaExecucaoAsync(id) });

    // Registo consultável mais tarde (data e utilizador)
    public async Task<IActionResult> Erros(int pagina = 1) => View(await erros.ListarAsync(Math.Max(1, pagina), 50));

    [HttpGet]
    public async Task<IActionResult> ExportarErros(Guid? id)
    {
        var lista = id is { } g ? await erros.DaExecucaoAsync(g) : (await erros.ListarAsync(1, 5000)).Itens;
        await audit.RegistarAsync("ExportacaoErrosImportacao", detalhe: id is null ? "todos" : $"execução {id}");
        Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        Response.Headers.ContentDisposition = $"attachment; filename=\"erros-importacao-{DateTime.Now:yyyyMMdd-HHmm}.xlsx\"";
        await xlsx.EscreverAsync(Response.Body, "Erros", ["Data", "Utilizador", "VIN", "Marca", "Modelo", "Mensagem"],
            Linhas(lista.Select(e => new object?[] { e.Quando, e.Utilizador, e.Vin, e.Marca, e.Modelo, e.Mensagem })), HttpContext.RequestAborted);
        return new EmptyResult();
    }

    // Exportação do que está filtrado no ecrã (todas as páginas), em fluxo contínuo
    [HttpGet]
    public async Task<IActionResult> Exportar(EscopoValidacao escopo = EscopoValidacao.PorImportar, string? texto = null, string? lote = null, bool? comErro = null)
    {
        await audit.RegistarAsync("ExportacaoExcel", detalhe: $"Validação; escopo={escopo}; texto={texto}; lote={lote}; comErro={comErro}");
        return await ExportacaoVeiculos.EscreverAsync(this, xlsx, veiculos.StreamValidacaoAsync(new ValidacaoFiltro(escopo, texto, lote, comErro)), "validacao");
    }

    private static async IAsyncEnumerable<object?[]> Linhas(IEnumerable<object?[]> l) { foreach (var x in l) { yield return x; await Task.CompletedTask; } }
}
