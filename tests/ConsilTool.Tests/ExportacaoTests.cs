using ClosedXML.Excel;
using ConsilTool.Infrastructure.Files;

namespace ConsilTool.Tests;

public class ExportacaoTests
{
    private static async IAsyncEnumerable<object?[]> Linhas()
    {
        yield return new object?[] { "VF7SXHMRVPT555584", 45044, null, true, new DateTime(2026, 12, 4, 9, 30, 0), "Texto com & < > \"aspas\"" };
        yield return new object?[] { "VF7SXHMRVPT555585", 0, "x", false, null, "linha\ncom\u0001controlo" };
        await Task.CompletedTask;
    }

    // O ficheiro escrito em fluxo contínuo tem de abrir noutro leitor de Excel e conter exatamente o que foi escrito
    [Fact]
    public async Task Xlsx_em_fluxo_continuo_pode_ser_lido_de_volta()
    {
        using var ms = new MemoryStream();
        await new XlsxWriter().EscreverAsync(ms, "Veículos", ["VIN", "Km", "Nota", "Importado", "Data", "Texto"], Linhas());
        ms.Position = 0;
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheet("Veículos");
        Assert.Equal("VIN", ws.Cell(1, 1).GetString());
        Assert.Equal("VF7SXHMRVPT555584", ws.Cell(2, 1).GetString());
        Assert.Equal(45044, ws.Cell(2, 2).GetDouble());
        Assert.Equal("Sim", ws.Cell(2, 4).GetString());
        Assert.Equal("04/12/2026 09:30", ws.Cell(2, 5).GetString());
        Assert.Equal("Texto com & < > \"aspas\"", ws.Cell(2, 6).GetString());     // escapes XML preservados
        Assert.Equal("Não", ws.Cell(3, 4).GetString());
        Assert.DoesNotContain('\u0001', ws.Cell(3, 6).GetString());              // caracteres de controlo removidos
        Assert.Equal(3, ws.LastRowUsed()!.RowNumber());
    }
}
