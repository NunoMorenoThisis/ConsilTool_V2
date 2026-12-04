namespace ConsilTool.Application.Options;

/// <summary>Limites configuráveis (secção "Veiculos" do appsettings).</summary>
public class VeiculoOptions
{
    public const string Secao = "Veiculos";
    public int ObservacoesMaxLength { get; set; } = 500;
    /// <summary>Tipos de importação aceites.</summary>
    // O binder de configuração junta os valores do appsettings ao valor por omissão: o setter elimina as repetições
    private string[] _tipos = { "Impus", "Novo", "Usado", "ImpTR" };
    public string[] TiposImport { get => _tipos; set => _tipos = value.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); }
}
