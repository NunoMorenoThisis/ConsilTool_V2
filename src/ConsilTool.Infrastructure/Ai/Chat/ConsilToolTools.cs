using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dapper;

namespace ConsilTool.Infrastructure.Ai.Chat;

// Todas estas ferramentas leem APENAS as vistas vw_Chat_* da base da ConsilTool, com o utilizador só de leitura.

/// <summary>Condições comuns às pesquisas de veículos (tudo parametrizado; colunas e vista fixas).</summary>
internal static class FiltroVeiculos
{
    public static readonly string[] Estados = { "PorValidar", "Validado", "ComErro", "Rejeitado", "Importado" };
    public static readonly string[] Origens = { "Manual", "Excel", "Pdf", "Texto" };

    public static JsonObject Propriedades() => new()
    {
        ["texto"] = new JsonObject { ["type"] = "string", ["description"] = "Parte do VIN, da matrícula, da marca ou do modelo" },
        ["estado"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(Estados.Select(e => (JsonNode?)JsonValue.Create(e)).ToArray()), ["description"] = "Estado do veículo (Importado = enviado para a faturação)" },
        ["origem"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(Origens.Select(e => (JsonNode?)JsonValue.Create(e)).ToArray()) },
        ["tipo_import"] = new JsonObject { ["type"] = "string", ["description"] = "Tipo de importação: Impus, Novo, Usado ou ImpTR" },
        ["criado_desde"] = new JsonObject { ["type"] = "string", ["description"] = "Inserido nesta aplicação desde (AAAA-MM-DD)" },
        ["criado_ate"] = new JsonObject { ["type"] = "string", ["description"] = "Inserido nesta aplicação até (AAAA-MM-DD, inclusive)" },
        ["importado_desde"] = new JsonObject { ["type"] = "string", ["description"] = "Enviado para a faturação desde (AAAA-MM-DD)" },
        ["importado_ate"] = new JsonObject { ["type"] = "string", ["description"] = "Enviado para a faturação até (AAAA-MM-DD, inclusive)" },
    };

    public static (string Where, DynamicParameters P) Montar(JsonElement e, Func<string, string?> txt, Func<string, string[], string?> escolha, Func<string, DateTime?> data)
    {
        var w = new StringBuilder("1=1"); var p = new DynamicParameters();
        if (txt("texto") is { } t) { w.Append(" AND (Vin LIKE @t OR REPLACE(REPLACE(Matricula,'-',''),' ','') LIKE @tm OR Marca LIKE @t OR Modelo LIKE @t OR MarcaTexto LIKE @t OR ModeloTexto LIKE @t)"); p.Add("t", "%" + ChatTool.EscaparLike(t) + "%"); p.Add("tm", "%" + ChatTool.EscaparLike(t.Replace("-", "").Replace(" ", "")) + "%"); }
        if (escolha("estado", Estados) is { } es) { w.Append(" AND Estado = @es"); p.Add("es", es); }
        if (escolha("origem", Origens) is { } o) { w.Append(" AND Origem = @o"); p.Add("o", o); }
        if (txt("tipo_import") is { } ti) { w.Append(" AND TipoImport = @ti"); p.Add("ti", ti); }
        if (data("criado_desde") is { } cd) { w.Append(" AND CriadoEm >= @cd"); p.Add("cd", cd.Date); }
        if (data("criado_ate") is { } ca) { w.Append(" AND CriadoEm < @ca"); p.Add("ca", ca.Date.AddDays(1)); }
        if (data("importado_desde") is { } id) { w.Append(" AND ImportadoEm >= @id"); p.Add("id", id.Date); }
        if (data("importado_ate") is { } ia) { w.Append(" AND ImportadoEm < @ia"); p.Add("ia", ia.Date.AddDays(1)); }
        return (w.ToString(), p);
    }
}

public class PesquisarVeiculosTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "pesquisar_veiculos";
    public override string Descricao => "Lista veículos guardados na ConsilTool (staging e já importados) com filtros. Devolve os campos principais e o total que cumpre os filtros.";
    public override bool Disponivel => lig.TemConsilTool;
    public override JsonObject Esquema { get { var p = FiltroVeiculos.Propriedades(); p["limite"] = Prop("integer", "Máximo de linhas (1 a 50, por omissão 20)"); return Objeto(p); } }

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var (w, p) = FiltroVeiculos.Montar(e, n => Txt(e, n), (n, v) => Escolha(e, n, v), n => Data(e, n));
        p.Add("n", Limite(e));
        await using var c = lig.ConsilTool();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) FROM dbo.vw_Chat_Veiculos WHERE {w}", p, cancellationToken: ct));
        var linhas = await c.QueryAsync(new CommandDefinition(
            $@"SELECT TOP (@n) Id, Vin, Matricula, MatriculaAnterior, Marca, Modelo, Km, TipoImport, Estado, Origem, FicheiroOrigem, CriadoEm, CriadoPor,
                      ImportadoEm, ImportadoPor, NumeroProcesso, Observacoes, MensagemErro
               FROM dbo.vw_Chat_Veiculos WHERE {w} ORDER BY Id DESC", p, cancellationToken: ct));
        return new { total, mostrados = linhas.Count(), linhas };
    }
}

public class ContarVeiculosTool(ChatLigacoes lig) : ChatTool
{
    // Agrupamentos permitidos: nome → expressão fixa (nunca vem da IA)
    private static readonly Dictionary<string, string> Grupos = new()
    {
        ["estado"] = "Estado", ["origem"] = "Origem", ["marca"] = "Marca", ["tipo_import"] = "TipoImport",
        ["inserido_por"] = "CriadoPor", ["importado_por"] = "ImportadoPor",
        ["dia_insercao"] = "CONVERT(varchar(10), CriadoEm, 23)", ["dia_importacao"] = "CONVERT(varchar(10), ImportadoEm, 23)",
        ["mes_importacao"] = "CONVERT(varchar(7), ImportadoEm, 23)",
    };

    public override string Nome => "contar_veiculos";
    public override string Descricao => "Conta veículos da ConsilTool, opcionalmente agrupados (por estado, origem, marca, tipo, utilizador, dia ou mês), com os mesmos filtros da pesquisa.";
    public override bool Disponivel => lig.TemConsilTool;
    public override JsonObject Esquema { get { var p = FiltroVeiculos.Propriedades(); p["agrupar_por"] = Prop("string", "Como agrupar a contagem", Grupos.Keys.ToArray()); return Objeto(p); } }

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var (w, p) = FiltroVeiculos.Montar(e, n => Txt(e, n), (n, v) => Escolha(e, n, v), n => Data(e, n));
        var g = Escolha(e, "agrupar_por", Grupos.Keys.ToArray());
        await using var c = lig.ConsilTool();
        if (g is null) return new { total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) FROM dbo.vw_Chat_Veiculos WHERE {w}", p, cancellationToken: ct)) };
        var expr = Grupos[g];   // expressão da lista fixa
        var linhas = await c.QueryAsync(new CommandDefinition(
            $"SELECT TOP (100) {expr} AS grupo, COUNT(*) AS total FROM dbo.vw_Chat_Veiculos WHERE {w} GROUP BY {expr} ORDER BY total DESC", p, cancellationToken: ct));
        return new { agrupado_por = g, linhas };
    }
}

public class ErrosImportacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "erros_importacao";
    public override string Descricao => "Erros ocorridos ao enviar veículos para a faturação (VIN, marca, modelo, mensagem, utilizador e data), do mais recente para o mais antigo.";
    public override bool Disponivel => lig.TemConsilTool;
    public override JsonObject Esquema => Objeto(new JsonObject { ["desde"] = Prop("string", "Desde a data (AAAA-MM-DD)"), ["limite"] = Prop("integer", "Máximo de linhas (1 a 50)") });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var p = new DynamicParameters(); p.Add("n", Limite(e)); var d = Data(e, "desde"); p.Add("d", d?.Date);
        await using var c = lig.ConsilTool();
        var linhas = await c.QueryAsync(new CommandDefinition(
            "SELECT TOP (@n) Quando, Utilizador, Vin, Marca, Modelo, Mensagem FROM dbo.vw_Chat_ErrosImportacao WHERE (@d IS NULL OR Quando >= @d) ORDER BY Quando DESC", p, cancellationToken: ct));
        return new { linhas };
    }
}

public class HistoricoVeiculoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "historico_veiculo";
    public override string Descricao => "Linha do tempo de um veículo da ConsilTool (inserção, edições, validações, importação, erros), identificado pelo VIN ou pela matrícula.";
    public override bool Disponivel => lig.TemConsilTool;
    public override JsonObject Esquema => Objeto(new JsonObject { ["vin"] = Prop("string", "VIN completo"), ["matricula"] = Prop("string", "Matrícula completa") });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var vin = Txt(e, "vin")?.Replace(" ", "").ToUpperInvariant(); var mat = Txt(e, "matricula");
        if (vin is null && mat is null) throw new ArgumentException("Indique o VIN ou a matrícula.");
        await using var c = lig.ConsilTool();
        var v = await c.QueryFirstOrDefaultAsync(new CommandDefinition(
            "SELECT TOP 1 Id, Vin, Matricula, Estado FROM dbo.vw_Chat_Veiculos WHERE (@v IS NOT NULL AND Vin = @v) OR (@m IS NOT NULL AND REPLACE(REPLACE(Matricula,'-',''),' ','') = REPLACE(REPLACE(@m,'-',''),' ',''))",
            new { v = vin, m = mat }, cancellationToken: ct));
        if (v is null) return new { encontrado = false };
        var eventos = await c.QueryAsync(new CommandDefinition(
            "SELECT TOP 100 Quando, Utilizador, Accao, Detalhe FROM dbo.vw_Chat_Auditoria WHERE VeiculoId = @id ORDER BY Quando, Id", new { id = (int)v.Id }, cancellationToken: ct));
        return new { encontrado = true, veiculo = v, eventos };
    }
}

public class EquivalenciasTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "equivalencias_modelos";
    public override string Descricao => "Equivalências memorizadas entre o texto de origem de um modelo e o modelo da faturação.";
    public override bool Disponivel => lig.TemConsilTool;
    public override JsonObject Esquema => Objeto(new JsonObject { ["texto"] = Prop("string", "Parte da marca, do texto de origem ou do modelo"), ["limite"] = Prop("integer", "Máximo de linhas (1 a 50)") });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var t = Txt(e, "texto"); var p = new DynamicParameters(); p.Add("n", Limite(e)); p.Add("t", t is null ? null : "%" + EscaparLike(t) + "%");
        await using var c = lig.ConsilTool();
        var linhas = await c.QueryAsync(new CommandDefinition(
            "SELECT TOP (@n) CodMarca, TextoOrigem, CodModelo, DescModelo, CriadoPor, CriadoEm FROM dbo.vw_Chat_Equivalencias WHERE (@t IS NULL OR CodMarca LIKE @t OR TextoOrigem LIKE @t OR DescModelo LIKE @t) ORDER BY CodMarca, TextoOrigem", p, cancellationToken: ct));
        return new { linhas };
    }
}
