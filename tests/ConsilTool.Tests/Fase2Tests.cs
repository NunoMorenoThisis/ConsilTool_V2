using System.Text.Json;
using ClosedXML.Excel;
using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Rules;
using ConsilTool.Infrastructure.Ai;
using ConsilTool.Infrastructure.Billing;
using ConsilTool.Infrastructure.Files;

namespace ConsilTool.Tests;

public class Fase2Tests
{
    // --- Normalização e semelhança de modelos ---
    [Theory]
    [InlineData("Citroen", "CITROEN")]
    [InlineData("CITROËN", "CITROEN")]          // Citroen e CITROËN são a mesma marca
    [InlineData("  2008   1.2  Puretech ", "2008 1.2 PURETECH")]
    public void Normalizar_remove_acentos_e_espacos(string entrada, string esperado) => Assert.Equal(esperado, TextoNormalizado.Normalizar(entrada));

    [Fact]
    public void Propostas_ordenam_pelo_mais_parecido()
    {
        var candidatos = new[] { ("1", "2008 1.2 Puretech"), ("2", "208 1.2 Puretech"), ("3", "Partner 1.5 BlueHDI") };
        var p = TextoNormalizado.Propostas("SUV 2008 Allure 130 S&S", candidatos);
        Assert.Equal("1", p[0].Codigo);                       // o 2008 é o mais parecido
        Assert.DoesNotContain(p, x => x.Codigo == "3");       // sem nada em comum não é proposto
    }

    // --- Leitura do Excel real de exemplo ---
    [Fact]
    public void Excel_de_exemplo_e_lido_pelo_nome_das_colunas()
    {
        using var f = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Dados", "ListaCarros.xlsx"));
        var r = new ExcelReader().Ler(f);
        Assert.NotEmpty(r.Linhas);
        Assert.All(r.Linhas, l => Assert.False(string.IsNullOrWhiteSpace(l.Vin)));
        Assert.Contains(r.Linhas, l => l.Marca == "Citroen" && !string.IsNullOrEmpty(l.Matricula));
        Assert.All(r.Linhas, l => Assert.True(l.LinhaOrigem > 4));       // cabeçalho na linha 4: os dados começam depois
    }

    private static MemoryStream Livro(Action<IXLWorksheet> preencher)
    {
        var ms = new MemoryStream();
        using (var wb = new XLWorkbook()) { preencher(wb.AddWorksheet("Folha")); wb.SaveAs(ms); }
        ms.Position = 0; return ms;
    }

    [Fact]
    public void Excel_sem_coluna_obrigatoria_da_erro_claro()
    {
        using var s = Livro(ws => { ws.Cell(1, 1).Value = "Vh code"; ws.Cell(1, 2).Value = "Brand"; ws.Cell(2, 1).Value = "VF7SXHMRVPT555584"; });
        var ex = Assert.Throws<ImportacaoException>(() => new ExcelReader().Ler(s));
        Assert.Contains("Model", ex.Message); Assert.Contains("Km", ex.Message); Assert.Contains("Cliente", ex.Message);
    }

    [Fact]
    public void Excel_ignora_linhas_vazias_e_aceita_colunas_em_qualquer_ordem()
    {
        using var s = Livro(ws =>
        {
            ws.Cell(1, 1).Value = "Título do ficheiro";                      // linha de título antes do cabeçalho
            string[] cab = { "Cliente", "Matrícula", "Km", "Model", "Brand", "Vh code", "Country" };
            for (int i = 0; i < cab.Length; i++) ws.Cell(3, i + 1).Value = cab[i];
            object[] l1 = { "Consilcar", "12-AB-34", 45044, "C3", "Citroen", "VF7SXHMRVPT555584", "Spain" };
            for (int i = 0; i < l1.Length; i++) ws.Cell(4, i + 1).Value = XLCellValue.FromObject(l1[i]);
            ws.Cell(6, 6).Value = "VF7SXHMRVPT555585";                     // linha 5 vazia
        });
        var r = new ExcelReader().Ler(s);
        Assert.Equal(2, r.Linhas.Count);
        Assert.Equal(("VF7SXHMRVPT555584", "Citroen", "C3", 45044, "12-AB-34", "Impus"), (r.Linhas[0].Vin, r.Linhas[0].Marca, r.Linhas[0].Modelo, r.Linhas[0].Km, r.Linhas[0].Matricula, r.Linhas[0].TipoImport));
        Assert.Equal(6, r.Linhas[1].LinhaOrigem);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("Consilcar", "Impus")]
    [InlineData(" CONSILCAR ", "Impus")]
    [InlineData("Willar", "ImpTR")]
    public void Cliente_define_o_tipo_de_importacao(string? cliente, string? esperado) =>
        Assert.Equal(esperado, ExcelReader.TipoPorCliente(cliente));

    // --- Resposta da IA ---
    [Fact]
    public void Resposta_da_IA_nunca_inventa_e_assinala_o_que_falta()
    {
        using var doc = JsonDocument.Parse("""
            { "veiculos": [
              { "linha": 2, "marca": "PEUGEOT", "modelo": "SUV 2008 Allure", "vin": "vr3ushnsknj718934", "matricula": "GJ-445-NE", "km": null, "campos_incertos": [] },
              { "linha": 3, "marca": "OPEL", "modelo": null, "vin": "CURTO", "matricula": null, "campos_incertos": ["matricula"] } ] }
            """);
        var l = ClaudeResponseMapper.Mapear(doc.RootElement);
        Assert.Equal("VR3USHNSKNJ718934", l[0].Vin);                       // VIN em maiúsculas
        Assert.Null(l[0].Km);                                              // km ausente fica vazio
        Assert.Equal(2, l[0].LinhaOrigem);
        Assert.Contains("modelo", l[1].Incertos!); Assert.Contains("vin", l[1].Incertos!); Assert.Contains("matricula", l[1].Incertos!);
    }

    // --- SQL do envio para a faturação, montado a partir da configuração ---
    [Fact]
    public void Insert_e_montado_da_configuracao_com_parametros()
    {
        var map = new Dictionary<string, string> { ["strChave"] = "{Matricula}", ["intTpID"] = "0", ["strNumChassis"] = "{Vin}" };
        var fontes = new Dictionary<string, object?> { ["Matricula"] = "AB1234", ["Vin"] = "VF7SXHMRVPT555584" };
        var (sql, p) = BillingSql.MontarInsert("dbo", "Tbl_Aut_Viaturas", map, fontes);
        Assert.Equal("INSERT INTO [dbo].[Tbl_Aut_Viaturas] ([strChave], [intTpID], [strNumChassis]) VALUES (@p0, @p1, @p2)", sql);
        Assert.Equal("AB1234", p.Get<string>("p0")); Assert.Equal("0", p.Get<string>("p1"));
    }

    [Fact]
    public void Configuracao_com_nome_malicioso_e_recusada()
    {
        var map = new Dictionary<string, string> { ["x]; DROP TABLE T; --"] = "{Vin}" };
        Assert.Throws<InvalidOperationException>(() => BillingSql.MontarInsert("dbo", "Tbl_Aut_Viaturas", map, new Dictionary<string, object?> { ["Vin"] = "A" }));
        Assert.Throws<InvalidOperationException>(() => BillingSql.MontarInsert("dbo", "T; DROP TABLE X", new Dictionary<string, string> { ["a"] = "1" }, new Dictionary<string, object?>()));
    }

    [Fact]
    public void Fonte_desconhecida_no_mapeamento_falha_cedo()
        => Assert.Throws<InvalidOperationException>(() => BillingSql.MontarInsert("dbo", "T", new Dictionary<string, string> { ["a"] = "{Inexistente}" }, new Dictionary<string, object?>()));
}
