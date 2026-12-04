using ConsilTool.Application.Abstractions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System.Globalization;

namespace ConsilTool.Infrastructure.Files;

/// <summary>
/// Escreve .xlsx linha a linha com o escritor SAX do Open XML (memória constante, serve para muitos registos).
/// O pacote é feito num ficheiro temporário (o formato precisa de acesso aleatório) e depois copiado para a resposta.
/// </summary>
public class XlsxWriter : IExcelWriter
{
    public async Task EscreverAsync(Stream destino, string folha, IReadOnlyList<string> cabecalhos, IAsyncEnumerable<object?[]> linhas, CancellationToken ct = default)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "consiltool-" + Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            using (var doc = SpreadsheetDocument.Create(tmp, SpreadsheetDocumentType.Workbook))
            {
                var wb = doc.AddWorkbookPart(); var ws = wb.AddNewPart<WorksheetPart>();
                using (var w = OpenXmlWriter.Create(ws))
                {
                    w.WriteStartElement(new Worksheet()); w.WriteStartElement(new SheetData());
                    EscreverLinha(w, cabecalhos.Cast<object?>().ToArray());
                    await foreach (var l in linhas.WithCancellation(ct)) EscreverLinha(w, l);
                    w.WriteEndElement(); w.WriteEndElement();
                }
                using (var w = OpenXmlWriter.Create(wb))
                {
                    w.WriteStartElement(new Workbook()); w.WriteStartElement(new Sheets());
                    w.WriteElement(new Sheet { Name = folha, SheetId = 1, Id = wb.GetIdOfPart(ws) });
                    w.WriteEndElement(); w.WriteEndElement();
                }
            }
            await using var fs = File.OpenRead(tmp);
            await fs.CopyToAsync(destino, ct);
        }
        finally { try { File.Delete(tmp); } catch { /* ficheiro temporário: limpa-se na próxima limpeza do sistema */ } }
    }

    private static void EscreverLinha(OpenXmlWriter w, object?[] valores)
    {
        w.WriteStartElement(new Row());
        foreach (var v in valores)
        {
            switch (v)
            {
                case null: w.WriteElement(new Cell()); break;
                case int or long or double or decimal:
                    w.WriteElement(new Cell { DataType = CellValues.Number, CellValue = new CellValue(Convert.ToString(v, CultureInfo.InvariantCulture)!) }); break;
                case DateTime d: Texto(w, d.ToString("dd/MM/yyyy HH:mm")); break;
                case bool b: Texto(w, b ? "Sim" : "Não"); break;
                default: Texto(w, v.ToString() ?? ""); break;
            }
        }
        w.WriteEndElement();
    }

    private static void Texto(OpenXmlWriter w, string s)
    {
        // remove caracteres de controlo que o XML não aceita
        s = new string(s.Where(c => c >= ' ' || c is '\t' or '\n' or '\r').ToArray());
        w.WriteElement(new Cell(new InlineString(new Text(s))) { DataType = CellValues.InlineString });
    }
}
