using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ConsilTool.Infrastructure.Ai.Chat;

/// <summary>
/// Ligações do chat: SEMPRE utilizadores de base de dados só de leitura, configurados à parte
/// (ChatConsilTool e ChatEmpWeb). Não há alternativa para as ligações com permissões de escrita.
/// </summary>
public class ChatLigacoes(IConfiguration cfg)
{
    public bool TemConsilTool => !string.IsNullOrWhiteSpace(cfg.GetConnectionString("ChatConsilTool"));
    public bool TemEmpWeb => !string.IsNullOrWhiteSpace(cfg.GetConnectionString("ChatEmpWeb"));
    public SqlConnection ConsilTool() => new(cfg.GetConnectionString("ChatConsilTool") ?? throw new InvalidOperationException("Falta ChatConsilTool."));
    public SqlConnection EmpWeb() => new(cfg.GetConnectionString("ChatEmpWeb") ?? throw new InvalidOperationException("Falta ChatEmpWeb."));
}

/// <summary>
/// Uma ferramenta de consulta fixa que a IA pode pedir. Os parâmetros são validados (listas fechadas, limites, datas)
/// e entram sempre como parâmetros SQL; a IA nunca fornece texto SQL.
/// </summary>
public abstract class ChatTool
{
    public const int LimiteMaximo = 50;

    public abstract string Nome { get; }
    public abstract string Descricao { get; }
    public abstract JsonObject Esquema { get; }
    public abstract bool Disponivel { get; }
    public abstract Task<object> ExecutarAsync(JsonElement entrada, CancellationToken ct);

    // --- leitura segura dos parâmetros ---
    protected static string? Txt(JsonElement e, string nome, int max = 100)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(nome, out var p) || p.ValueKind != JsonValueKind.String) return null;
        var s = p.GetString()?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return s.Length <= max ? s : throw new ArgumentException($"O parâmetro '{nome}' é demasiado longo.");
    }

    /// <summary>Texto que tem de estar numa lista fechada de valores.</summary>
    protected static string? Escolha(JsonElement e, string nome, params string[] validos)
    {
        var s = Txt(e, nome);
        if (s is null) return null;
        return validos.FirstOrDefault(v => string.Equals(v, s, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"Valor inválido para '{nome}'. Valores possíveis: {string.Join(", ", validos)}.");
    }

    protected static DateTime? Data(JsonElement e, string nome)
    {
        var s = Txt(e, nome, 30);
        if (s is null) return null;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d
            : throw new ArgumentException($"Data inválida em '{nome}' (use AAAA-MM-DD).");
    }

    protected static int Inteiro(JsonElement e, string nome, int porOmissao, int min, int max)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(nome, out var p) || p.ValueKind != JsonValueKind.Number || !p.TryGetInt32(out var v)) return porOmissao;
        return Math.Clamp(v, min, max);
    }

    protected static int Limite(JsonElement e) => Inteiro(e, "limite", 20, 1, LimiteMaximo);

    /// <summary>Escapa % _ [ para usar o texto num LIKE como texto literal.</summary>
    public static string EscaparLike(string s) => s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");

    // --- construção de esquemas JSON ---
    protected static JsonObject Prop(string tipo, string descricao, params string[] valores)
    {
        var o = new JsonObject { ["type"] = tipo, ["description"] = descricao };
        if (valores.Length > 0) o["enum"] = new JsonArray(valores.Select(v => (JsonNode?)JsonValue.Create(v)).ToArray());
        return o;
    }

    protected static JsonObject Objeto(JsonObject propriedades, params string[] obrigatorios) => new()
    {
        ["type"] = "object", ["properties"] = propriedades, ["required"] = new JsonArray(obrigatorios.Select(v => (JsonNode?)JsonValue.Create(v)).ToArray()),
    };
}
