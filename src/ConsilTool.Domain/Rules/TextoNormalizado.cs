using System.Globalization;
using System.Text;

namespace ConsilTool.Domain.Rules;

/// <summary>Normalização e semelhança de textos de marca/modelo (sem acentos, maiúsculas, sem espaços a mais).</summary>
public static class TextoNormalizado
{
    public static string Normalizar(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);   // remove acentos
        // colapsa espaços
        return string.Join(' ', sb.ToString().ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static HashSet<string> Tokens(string n) =>
        n.Split(new[] { ' ', '-', '/', '.', ',', '(', ')' }, StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    /// <summary>0..1: quanto o candidato se parece com o texto de origem (mistura Jaccard com cobertura dos tokens da origem).</summary>
    public static double Semelhanca(string origem, string candidato)
    {
        var a = Tokens(Normalizar(origem)); var b = Tokens(Normalizar(candidato));
        if (a.Count == 0 || b.Count == 0) return 0;
        var inter = a.Intersect(b).Count();
        double jaccard = inter / (double)a.Union(b).Count();
        double cobertura = inter / (double)Math.Min(a.Count, b.Count);   // o candidato "2008 1.2 PURETECH" cobre "2008 Allure"
        return 0.5 * jaccard + 0.5 * cobertura;
    }

    /// <summary>Os candidatos mais parecidos, do melhor para o pior (só os com alguma semelhança).</summary>
    public static IReadOnlyList<(string Codigo, string Descricao, double Pontos)> Propostas(
        string origem, IEnumerable<(string Codigo, string Descricao)> candidatos, int max = 5) =>
        candidatos.Select(c => (c.Codigo, c.Descricao, Pontos: Semelhanca(origem, c.Descricao)))
                  .Where(x => x.Pontos > 0).OrderByDescending(x => x.Pontos).ThenBy(x => x.Descricao).Take(max).ToList();
}
