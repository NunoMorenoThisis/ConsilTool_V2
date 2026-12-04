using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace ConsilTool.Infrastructure.Ai.Chat;

/// <summary>
/// Validação de SQL de leitura escrito pela IA. Defesa em profundidade: a ligação do chat já é de um utilizador SQL só de leitura;
/// aqui só se aceita UMA instrução SELECT (ou WITH…SELECT), sem comentários, sem escrita, sem execução e sem tabelas de utilizadores.
/// </summary>
public static partial class SqlSomenteLeitura
{
    public const int MaxCaracteres = 4000;

    // Palavras que nunca podem aparecer fora de texto entre aspas
    private static readonly HashSet<string> Proibidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "INSERT","UPDATE","DELETE","MERGE","DROP","ALTER","CREATE","TRUNCATE","EXEC","EXECUTE","GRANT","REVOKE","DENY","INTO",
        "OPENROWSET","OPENQUERY","OPENDATASOURCE","OPENXML","BULK","WAITFOR","DBCC","BACKUP","RESTORE","KILL","SHUTDOWN","RECONFIGURE",
        "USE","SET","DECLARE","BEGIN","COMMIT","ROLLBACK","SAVE","GO","PRINT","RAISERROR","THROW","CHECKPOINT","READTEXT","WRITETEXT","UPDATETEXT",
        "FETCH","CURSOR","TRIGGER","MASTER","MSDB","TEMPDB","MODEL","SYS","SYSOBJECTS","SYSCOLUMNS","SYSUSERS","SYSLOGINS","SYSDATABASES","SYSCOMMENTS",
    };

    /// <summary>Devolve o SQL limpo (sem ';' final) ou lança ArgumentException com o motivo, para a IA corrigir.</summary>
    public static string Validar(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql)) throw new ArgumentException("Falta o SQL.");
        sql = sql.Trim();
        if (sql.Length > MaxCaracteres) throw new ArgumentException($"SQL demasiado longo (máximo {MaxCaracteres} caracteres).");
        if (sql.Contains("--") || sql.Contains("/*") || sql.Contains("*/")) throw new ArgumentException("Não são permitidos comentários no SQL.");
        if (sql.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t'))) throw new ArgumentException("Caracteres inválidos no SQL.");

        // Retira o texto entre aspas (para não confundir palavras dentro de valores) e rejeita aspas por fechar
        var semTexto = Literais().Replace(sql, "''");
        if (semTexto.Count(c => c == '\'') != semTexto.Count(c => c == '\'') || semTexto.Replace("''", "").Contains('\'')) throw new ArgumentException("Aspas por fechar.");

        // Identificadores entre [] ou "" passam a palavras normais, para a lista de proibidos também os apanhar
        var limpo = Delimitados().Replace(semTexto, m => " " + m.Groups[1].Value + " ");

        var corpo = limpo.TrimEnd().TrimEnd(';');
        if (corpo.Contains(';')) throw new ArgumentException("Só é permitida uma instrução.");
        var palavras = Palavra().Matches(corpo).Select(m => m.Value).ToList();
        if (palavras.Count == 0 || !(palavras[0].Equals("SELECT", StringComparison.OrdinalIgnoreCase) || palavras[0].Equals("WITH", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Só são permitidas consultas SELECT (ou WITH … SELECT).");
        if (palavras.FirstOrDefault(Proibidas.Contains) is { } p) throw new ArgumentException($"Palavra não permitida: {p.ToUpperInvariant()}.");
        if (palavras.FirstOrDefault(w => w.StartsWith("ASPNET", StringComparison.OrdinalIgnoreCase)) is not null)
            throw new ArgumentException("As tabelas de utilizadores e perfis (AspNet*) não são acessíveis.");
        if (palavras.FirstOrDefault(w => w.StartsWith("XP_", StringComparison.OrdinalIgnoreCase) || w.StartsWith("SP_", StringComparison.OrdinalIgnoreCase)) is not null)
            throw new ArgumentException("Não é permitido chamar procedimentos de sistema.");
        if (corpo.Contains("@@")) throw new ArgumentException("Variáveis de sistema não são permitidas.");
        return sql.TrimEnd().TrimEnd(';');
    }

    [GeneratedRegex(@"N?'(?:[^']|'')*'")] private static partial Regex Literais();
    [GeneratedRegex(@"\[([^\]]*)\]|""([^""]*)""")] private static partial Regex Delimitados();
    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")] private static partial Regex Palavra();
}

/// <summary>Base das ferramentas de SELECT livre: execução limitada (linhas, tempo, tamanho das células).</summary>
public abstract class SqlLivreTool : ChatTool
{
    private const int MaxLinhas = 200, MaxCelula = 300, Segundos = 20;
    protected abstract SqlConnection Abrir();
    protected abstract string BaseDados { get; }

    public override JsonObject Esquema => Objeto(new JsonObject { ["sql"] = Prop("string", "Uma única consulta T-SQL (SELECT ou WITH…SELECT), sem comentários nem ';' no meio. Use TOP e filtros.") }, "sql");
    protected string Dica => $"Executa um SELECT de T-SQL (SQL Server) só de leitura na base de dados {BaseDados}, sem as vistas limitadoras: pode consultar qualquer tabela. " +
        $"Máximo {MaxLinhas} linhas e {Segundos}s. Para descobrir tabelas e colunas use INFORMATION_SCHEMA.TABLES / INFORMATION_SCHEMA.COLUMNS. Se der erro, corrija e tente de novo.";

    public override async Task<object> ExecutarAsync(JsonElement e, CancellationToken ct)
    {
        var sql = SqlSomenteLeitura.Validar(Txt(e, "sql", SqlSomenteLeitura.MaxCaracteres));
        await using var c = Abrir();
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = Segundos };
        try
        {
            await using var r = await cmd.ExecuteReaderAsync(ct);
            var colunas = Enumerable.Range(0, r.FieldCount).Select(r.GetName).ToList();
            var linhas = new List<Dictionary<string, object?>>(); var cortado = false;
            while (await r.ReadAsync(ct))
            {
                if (linhas.Count >= MaxLinhas) { cortado = true; break; }
                var l = new Dictionary<string, object?>();
                for (var i = 0; i < r.FieldCount; i++) l[string.IsNullOrEmpty(colunas[i]) ? $"coluna{i + 1}" : colunas[i]] = Valor(r.GetValue(i));
                linhas.Add(l);
            }
            return new { mostrados = linhas.Count, cortado_aos = cortado ? MaxLinhas : (int?)null, linhas };
        }
        catch (SqlException ex)
        {
            // Erro de SQL volta à IA como ArgumentException (mensagem curta) para ela corrigir a consulta
            throw new ArgumentException("Erro SQL: " + ex.Message);
        }
    }

    private static object? Valor(object v) => v switch
    {
        DBNull => null,
        byte[] => "[binário]",
        string s => s.Length > MaxCelula ? s[..MaxCelula] + "…" : s,
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss"),
        _ => v,
    };
}

public class SqlFaturacaoTool(ChatLigacoes lig) : SqlLivreTool
{
    public override string Nome => "sql_faturacao";
    public override string Descricao => Dica;
    public override bool Disponivel => lig.TemEmpWeb;
    protected override string BaseDados => "da faturação (Emp_WEB)";
    protected override SqlConnection Abrir() => lig.EmpWeb();
}

public class SqlConsilToolTool(ChatLigacoes lig) : SqlLivreTool
{
    public override string Nome => "sql_consiltool";
    public override string Descricao => Dica + " Tabelas principais: Veiculos, ImportacaoErros, AuditEntries, EquivalenciasModelo (as tabelas AspNet* de utilizadores estão bloqueadas).";
    public override bool Disponivel => lig.TemConsilTool;
    protected override string BaseDados => "da ConsilTool (veículos, importações, auditoria)";
    protected override SqlConnection Abrir() => lig.ConsilTool();
}
