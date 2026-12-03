namespace ConsilTool.Domain.Rules;

/// <summary>Regra da matrícula, que na faturação é também a chave da viatura (strChave).</summary>
public static class Matricula
{
    /// <summary>Remove hífenes, espaços e maiúsculas, para contar caracteres e pesquisar.</summary>
    public static string Normalizar(string? m) =>
        (m ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();

    /// <summary>
    /// Se a matrícula tiver mais de 6 caracteres (sem hífenes/espaços), passa a ser os últimos 6 do VIN
    /// e a original vai para "anterior". Com 6 ou menos mantém-se tal como vem.
    /// </summary>
    public static (string Final, string? Anterior) Resolver(string? matricula, string vin)
    {
        var original = (matricula ?? "").Trim();
        if (Normalizar(original).Length <= 6) return (original, null);
        var v = Vin.Normalizar(vin);
        var ultimos = v.Length >= 6 ? v[^6..] : v;
        return (ultimos, original);
    }
}
