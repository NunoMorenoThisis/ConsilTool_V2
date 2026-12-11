using ClosedXML.Excel;
using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Rules;

namespace ConsilTool.Infrastructure.Files;

/// <summary>
/// Lê o Excel de importação. Localiza as colunas pelo NOME do cabeçalho (não pela posição), procura o cabeçalho
/// nas primeiras linhas (o ficheiro tem um título antes), ignora linhas vazias e colunas que não interessam.
/// </summary>
public class ExcelReader : IExcelReader
{
    private const int LinhasProcuraCabecalho = 25;

    public ResultadoLeitura Ler(Stream xlsx)
    {
        XLWorkbook wb;
        try { wb = new XLWorkbook(xlsx); }
        catch (Exception) { throw new ImportacaoException("O ficheiro não é um Excel (.xlsx) válido."); }
        using var _ = wb;
        var ws = wb.Worksheets.FirstOrDefault() ?? throw new ImportacaoException("O ficheiro Excel não tem folhas.");

        // Cabeçalho: a primeira linha (até à 25.ª) que tem a coluna "Vh code"
        IXLRow? cab = null;
        for (int r = 1; r <= LinhasProcuraCabecalho && cab is null; r++)
            if (ws.Row(r).CellsUsed().Any(c => Chave(c) == "VH CODE")) cab = ws.Row(r);
        if (cab is null) throw new ImportacaoException("Não encontrei a linha de cabeçalhos: falta a coluna 'Vh code'.");

        var colunas = new Dictionary<string, int>();
        foreach (var c in cab.CellsUsed())
        {
            var k = Chave(c);
            if (k == "VH CODE") colunas.TryAdd("vin", c.Address.ColumnNumber);
            else if (k == "BRAND") colunas.TryAdd("marca", c.Address.ColumnNumber);
            else if (k == "MODEL") colunas.TryAdd("modelo", c.Address.ColumnNumber);
            else if (k == "KM") colunas.TryAdd("km", c.Address.ColumnNumber);
            else if (k.StartsWith("MATRICULA")) colunas.TryAdd("matricula", c.Address.ColumnNumber);   // "matrículas"
            else if (k == "CLIENTE") colunas.TryAdd("cliente", c.Address.ColumnNumber);                 // layout v3: o cliente define o TipoImport
            else if (k is "OBSERVACOES" or "OBS") colunas.TryAdd("obs", c.Address.ColumnNumber);        // opcional
        }
        var nomes = new Dictionary<string, string> { ["vin"] = "Vh code", ["marca"] = "Brand", ["modelo"] = "Model", ["km"] = "Km", ["matricula"] = "Matrícula", ["cliente"] = "Cliente" };
        var falta = nomes.Where(n => !colunas.ContainsKey(n.Key)).Select(n => n.Value).ToList();
        if (falta.Count > 0) throw new ImportacaoException($"Faltam colunas no ficheiro: {string.Join(", ", falta)}.");

        string? Txt(IXLRow row, string col) => colunas.TryGetValue(col, out var n) ? Limpar(row.Cell(n).GetFormattedString()) : null;

        var linhas = new List<LinhaImportada>(); var avisos = new List<string>();
        var ultima = ws.LastRowUsed()?.RowNumber() ?? cab.RowNumber();
        for (int r = cab.RowNumber() + 1; r <= ultima; r++)
        {
            var row = ws.Row(r);
            var vin = Txt(row, "vin"); var marca = Txt(row, "marca"); var modelo = Txt(row, "modelo"); var mat = Txt(row, "matricula");
            if (vin is null && marca is null && modelo is null && mat is null) continue;      // linha vazia
            int? km = null;
            if (colunas.TryGetValue("km", out var ck))
            {
                var cel = row.Cell(ck);
                if (cel.DataType == XLDataType.Number) km = (int)Math.Round(cel.GetDouble());
                else if (Limpar(cel.GetFormattedString()) is { } t) { var d = new string(t.Where(char.IsDigit).ToArray()); if (d != "" && int.TryParse(d, out var k)) km = k; else avisos.Add($"Linha {r}: Km '{t}' não reconhecido (ficou 0)."); }
            }
            linhas.Add(new LinhaImportada(vin, marca, modelo, km, mat, TipoPorCliente(Txt(row, "cliente")), r, Txt(row, "obs")));
        }
        if (linhas.Count == 0) avisos.Add("O ficheiro não tem veículos abaixo do cabeçalho.");
        return new ResultadoLeitura(linhas, avisos);
    }

    /// <summary>Cliente vazio → sem tipo (o operador escolhe); "Consilcar" → Impus; qualquer outro cliente → ImpTR.</summary>
    public static string? TipoPorCliente(string? cliente) =>
        string.IsNullOrWhiteSpace(cliente) ? null
        : TextoNormalizado.Normalizar(cliente) == "CONSILCAR" ? "Impus" : "ImpTR";

    private static string Chave(IXLCell c) => TextoNormalizado.Normalizar(c.GetFormattedString());
    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
