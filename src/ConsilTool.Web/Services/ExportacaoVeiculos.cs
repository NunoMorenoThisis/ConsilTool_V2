using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ConsilTool.Web.Services;

/// <summary>Colunas e escrita da exportação de veículos para Excel (todos os campos, estado, as duas datas e observações).</summary>
public static class ExportacaoVeiculos
{
    private static readonly string[] Cabecalhos =
    { "VIN", "Matrícula", "Matrícula anterior", "Marca (código)", "Marca", "Modelo (código)", "Modelo", "Km", "Tipo de importação", "Estado", "Para importar",
      "Mensagem", "Origem", "Ficheiro de origem", "Linha de origem", "Marca (texto origem)", "Modelo (texto origem)", "Campos incertos",
      "Inserido nesta aplicação", "Inserido por", "Inserido na faturação", "Importado por", "N.º processo", "Rejeitado em", "Rejeitado por", "Observações" };

    private static object?[] Linha(Veiculo v) => new object?[]
    { v.Vin, v.Matricula, v.MatriculaAnterior, v.CodMarca, v.DescMarca, v.CodModelo, v.DescModelo, v.Km, v.TipoImport, v.Estado.ToString(), v.Selecionado,
      v.MensagemErro, v.Origem.ToString(), v.FicheiroOrigem, v.LinhaOrigem, v.MarcaTexto, v.ModeloTexto, v.CamposIncertos,
      v.CriadoEm, v.CriadoPor, v.ImportadoEm, v.ImportadoPor, v.NumeroProcesso, v.RejeitadoEm, v.RejeitadoPor, v.Observacoes };

    public static async Task<IActionResult> EscreverAsync(ControllerBase c, IExcelWriter w, IAsyncEnumerable<Veiculo> veiculos, string nome)
    {
        c.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        c.Response.Headers.ContentDisposition = $"attachment; filename=\"{nome}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx\"";
        await w.EscreverAsync(c.Response.Body, "Veículos", Cabecalhos, Mapear(veiculos), c.HttpContext.RequestAborted);
        return new EmptyResult();
    }

    private static async IAsyncEnumerable<object?[]> Mapear(IAsyncEnumerable<Veiculo> vs) { await foreach (var v in vs) yield return Linha(v); }
}
