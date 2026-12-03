namespace ConsilTool.Application.Options;

/// <summary>Limites configuráveis (secção "Veiculos" do appsettings).</summary>
public class VeiculoOptions
{
    public const string Secao = "Veiculos";
    public int ObservacoesMaxLength { get; set; } = 500;
    /// <summary>Tipos de importação aceites.</summary>
    public string[] TiposImport { get; set; } = { "Impus", "Novo", "Usado", "ImpTR" };
}
