using System.Text.Json;
using System.Text.Json.Nodes;
using Dapper;

namespace ConsilTool.Infrastructure.Ai.Chat;

// Consultas parametrizadas FIXAS à Emp_WEB, com o utilizador só de leitura (ChatEmpWeb). Não se criam vistas na Emp_WEB:
// cada ferramenta lê só as colunas permitidas. Dados pessoais (proprietário, contactos, moradas, NIF…) NUNCA são selecionados.

public class ViaturasFaturacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "consultar_viaturas_faturacao";
    public override string Descricao => "Consulta viaturas já registadas na base de dados de faturação (Tbl_Aut_Viaturas): chave, matrícula, VIN, marca, modelo, km, datas e utilizador.";
    public override bool Disponivel => lig.TemEmpWeb;
    public override JsonObject Esquema => Objeto(new JsonObject
    {
        ["vin"] = Prop("string", "Parte do VIN"), ["matricula"] = Prop("string", "Parte da matrícula"), ["marca"] = Prop("string", "Parte do nome da marca"),
        ["aberta_desde"] = Prop("string", "Viaturas abertas desde (AAAA-MM-DD)"), ["aberta_ate"] = Prop("string", "Viaturas abertas até (AAAA-MM-DD, inclusive)"),
        ["login"] = Prop("string", "Utilizador que a criou (exato)"), ["limite"] = Prop("integer", "Máximo de linhas (1 a 50)"),
    });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var w = new System.Text.StringBuilder("1=1"); var p = new DynamicParameters(); p.Add("n", Limite(e));
        if (Txt(e, "vin") is { } vin) { w.Append(" AND REPLACE(v.strNumChassis,' ','') LIKE @vin"); p.Add("vin", "%" + EscaparLike(vin.Replace(" ", "")) + "%"); }
        if (Txt(e, "matricula") is { } m) { w.Append(" AND REPLACE(REPLACE(v.strMatricula,'-',''),' ','') LIKE @mat"); p.Add("mat", "%" + EscaparLike(m.Replace("-", "").Replace(" ", "")) + "%"); }
        if (Txt(e, "marca") is { } ma) { w.Append(" AND mr.strDescricao LIKE @marca"); p.Add("marca", "%" + EscaparLike(ma) + "%"); }
        if (Data(e, "aberta_desde") is { } d1) { w.Append(" AND v.dtmDataAbertura >= @d1"); p.Add("d1", d1.Date); }
        if (Data(e, "aberta_ate") is { } d2) { w.Append(" AND v.dtmDataAbertura < @d2"); p.Add("d2", d2.Date.AddDays(1)); }
        if (Txt(e, "login") is { } lg) { w.Append(" AND v.strLogin = @login"); p.Add("login", lg); }
        const string de = @"FROM dbo.Tbl_Aut_Viaturas v
            LEFT JOIN dbo.Tbl_Aut_Marcas mr ON mr.strCodigo = v.strCodMarca
            LEFT JOIN dbo.Tbl_Aut_Modelos mo ON mo.strCodMarca = v.strCodMarca AND mo.strCodigo = v.strCodModelo";
        await using var c = lig.EmpWeb();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {de} WHERE {w}", p, cancellationToken: ct));
        var linhas = await c.QueryAsync(new CommandDefinition(
            $@"SELECT TOP (@n) v.strChave AS Chave, v.strMatricula AS Matricula, v.strNumChassis AS Vin, mr.strDescricao AS Marca, mo.strDescricao AS Modelo,
                      v.strKilometragem AS Km, v.dtmDataAbertura AS DataAbertura, v.dtmEntrada AS DataEntrada, v.strLogin AS Login
               {de} WHERE {w} ORDER BY v.dtmDataAbertura DESC", p, cancellationToken: ct));
        return new { total, mostrados = linhas.Count(), linhas };
    }
}

public class ProcessosFaturacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "consultar_processos_faturacao";
    public override string Descricao => "Consulta processos de viaturas na faturação (Mov_Std_Processos): exercício, tipo, número, viatura, data, utilizador e estado. Não inclui dados de clientes.";
    public override bool Disponivel => lig.TemEmpWeb;
    public override JsonObject Esquema => Objeto(new JsonObject
    {
        ["exercicio"] = Prop("string", "Ano do exercício, por exemplo 2026"), ["tipo"] = Prop("string", "Tipo de processo: Impus, Novo, Usado, ImpTR…"),
        ["chave_viatura"] = Prop("string", "Chave (matrícula) da viatura"), ["desde"] = Prop("string", "Processos desde (AAAA-MM-DD)"),
        ["login"] = Prop("string", "Utilizador que o criou (exato)"), ["limite"] = Prop("integer", "Máximo de linhas (1 a 50)"),
    });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var w = new System.Text.StringBuilder("1=1"); var p = new DynamicParameters(); p.Add("n", Limite(e));
        if (Txt(e, "exercicio", 4) is { } ex) { w.Append(" AND strCodExercicio = @ex"); p.Add("ex", ex); }
        if (Txt(e, "tipo", 20) is { } t) { w.Append(" AND strAbrevTpProcesso = @t"); p.Add("t", t); }
        if (Txt(e, "chave_viatura", 30) is { } ch) { w.Append(" AND strChaveViatura = @ch"); p.Add("ch", ch); }
        if (Data(e, "desde") is { } d) { w.Append(" AND dtmData >= @d"); p.Add("d", d.Date); }
        if (Txt(e, "login") is { } lg) { w.Append(" AND strLogin = @lg"); p.Add("lg", lg); }
        await using var c = lig.EmpWeb();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) FROM dbo.Mov_Std_Processos WHERE {w}", p, cancellationToken: ct));
        var linhas = await c.QueryAsync(new CommandDefinition(
            $@"SELECT TOP (@n) strCodExercicio AS Exercicio, strCodSeccao AS Seccao, strAbrevTpProcesso AS Tipo, intNumero AS Numero, strNumero AS NumeroTexto,
                      strChaveViatura AS ChaveViatura, dtmData AS Data, dtmDataAbertura AS DataAbertura, strLogin AS Login, strAplicacaoOrigem AS Origem, intCodEstado AS Estado
               FROM dbo.Mov_Std_Processos WHERE {w} ORDER BY dtmDataAbertura DESC", p, cancellationToken: ct));
        return new { total, mostrados = linhas.Count(), linhas };
    }
}

public class NumeradoresFaturacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "consultar_numeradores";
    public override string Descricao => "Último número usado por tipo de processo em cada exercício (Tbl_Numeradores, numerador tipo 17).";
    public override bool Disponivel => lig.TemEmpWeb;
    public override JsonObject Esquema => Objeto(new JsonObject { ["exercicio"] = Prop("string", "Ano do exercício, por exemplo 2026") });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        await using var c = lig.EmpWeb();
        var linhas = await c.QueryAsync(new CommandDefinition(
            @"SELECT strCodExercicio AS Exercicio, strCodSeccao AS Seccao, strAbrevTpDoc AS Tipo, intNum_Mes00 AS UltimoNumeroUsado
              FROM dbo.Tbl_Numeradores WHERE intTpNumerador = 17 AND (@ex IS NULL OR strCodExercicio = @ex) ORDER BY strCodExercicio DESC, strAbrevTpDoc",
            new { ex = Txt(e, "exercicio", 4) }, cancellationToken: ct));
        return new { linhas };
    }
}

public class MarcasModelosFaturacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "consultar_marcas_modelos";
    public override string Descricao => "Marcas e modelos existentes na faturação. Sem 'marca', lista marcas; com 'marca', lista os modelos dessa marca (opcionalmente filtrados por texto).";
    public override bool Disponivel => lig.TemEmpWeb;
    public override JsonObject Esquema => Objeto(new JsonObject
    {
        ["marca"] = Prop("string", "Parte do nome da marca"), ["texto_modelo"] = Prop("string", "Parte do nome do modelo"), ["limite"] = Prop("integer", "Máximo de linhas (1 a 50)"),
    });

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var marca = Txt(e, "marca"); var tm = Txt(e, "texto_modelo"); var n = Limite(e);
        await using var c = lig.EmpWeb();
        if (marca is null)
            return new { marcas = await c.QueryAsync(new CommandDefinition("SELECT TOP (@n) strCodigo AS Codigo, strDescricao AS Descricao FROM dbo.Tbl_Aut_Marcas WHERE (@t IS NULL OR strDescricao LIKE @t) ORDER BY strDescricao",
                new { n, t = tm is null ? null : "%" + EscaparLike(tm) + "%" }, cancellationToken: ct)) };
        return new { modelos = await c.QueryAsync(new CommandDefinition(
            @"SELECT TOP (@n) mo.strCodMarca AS CodMarca, mr.strDescricao AS Marca, mo.strCodigo AS Codigo, mo.strDescricao AS Descricao
              FROM dbo.Tbl_Aut_Modelos mo JOIN dbo.Tbl_Aut_Marcas mr ON mr.strCodigo = mo.strCodMarca
              WHERE mr.strDescricao LIKE @m AND (@t IS NULL OR mo.strDescricao LIKE @t) ORDER BY mo.strDescricao",
            new { n, m = "%" + EscaparLike(marca) + "%", t = tm is null ? null : "%" + EscaparLike(tm) + "%" }, cancellationToken: ct)) };
    }
}

public class TiposProcessoFaturacaoTool(ChatLigacoes lig) : ChatTool
{
    public override string Nome => "consultar_tipos_processo";
    public override string Descricao => "Tipos de processo da faturação (Tbl_Aut_TiposProcessos): abreviatura, descrição, estado inicial e IVA de 2.ª mão.";
    public override bool Disponivel => lig.TemEmpWeb;
    public override JsonObject Esquema => Objeto(new JsonObject());

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        await using var c = lig.EmpWeb();
        return new { linhas = await c.QueryAsync(new CommandDefinition(
            "SELECT strAbreviatura AS Abreviatura, strDescricao AS Descricao, intCodEstadoInicial AS EstadoInicial, bitIva2Mao AS Iva2Mao FROM dbo.Tbl_Aut_TiposProcessos ORDER BY strAbreviatura", cancellationToken: ct)) };
    }
}
