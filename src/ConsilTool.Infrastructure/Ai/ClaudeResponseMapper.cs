using System.Text.Json;
using ConsilTool.Application.Abstractions;
using ConsilTool.Domain.Rules;

namespace ConsilTool.Infrastructure.Ai;

/// <summary>Converte a resposta estruturada da IA em linhas de staging. Nunca inventa valores: o que falta fica vazio e assinalado.</summary>
public static class ClaudeResponseMapper
{
    /// <param name="input">Objeto { "veiculos": [ ... ] } devolvido pela ferramenta registar_veiculos.</param>
    public static IReadOnlyList<LinhaImportada> Mapear(JsonElement input)
    {
        var r = new List<LinhaImportada>();
        if (!input.TryGetProperty("veiculos", out var arr) || arr.ValueKind != JsonValueKind.Array) return r;
        foreach (var e in arr.EnumerateArray())
        {
            string? S(string n) => e.TryGetProperty(n, out var p) && p.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.GetString()) ? p.GetString()!.Trim() : null;
            int? I(string n) => e.TryGetProperty(n, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i) ? i : null;

            var incertos = new List<string>();
            if (e.TryGetProperty("campos_incertos", out var ci) && ci.ValueKind == JsonValueKind.Array)
                incertos.AddRange(ci.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.ToLowerInvariant()));
            var vin = S("vin") is { } v ? Vin.Normalizar(v) : null;
            if (vin is not null && !Vin.EhValido(vin) && !incertos.Contains("vin")) incertos.Add("vin");   // VIN mal formado: assinala
            if (S("marca") is null && !incertos.Contains("marca")) incertos.Add("marca");
            if (S("modelo") is null && !incertos.Contains("modelo")) incertos.Add("modelo");

            r.Add(new LinhaImportada(vin, S("marca"), S("modelo"), I("km"), S("matricula"), null, I("linha"), null, incertos));
        }
        return r;
    }
}
