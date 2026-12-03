using System.Text.RegularExpressions;

namespace ConsilTool.Domain.Rules;

/// <summary>Regras do VIN (chassis): 17 alfanuméricos, sem espaços nem símbolos, em maiúsculas.</summary>
public static partial class Vin
{
    [GeneratedRegex("^[A-Z0-9]{17}$")]
    private static partial Regex Formato();

    /// <summary>Converte para maiúsculas e remove espaços nas pontas (os restantes espaços tornam o VIN inválido).</summary>
    public static string Normalizar(string? vin) => (vin ?? "").Trim().ToUpperInvariant();

    public static bool EhValido(string? vin) => Formato().IsMatch(Normalizar(vin));

    /// <summary>Chave de comparação com a Emp_WEB, onde há chassis com espaços: ignora espaços e maiúsculas.</summary>
    public static string ChaveComparacao(string? vin) => (vin ?? "").Replace(" ", "").ToUpperInvariant();
}
