using ConsilTool.Application.Options;
using Microsoft.Extensions.Configuration;

namespace ConsilTool.Tests;

public class OpcoesTests
{
    // O binder junta os arrays do appsettings aos valores por omissão: não pode haver repetições
    [Fact]
    public void Arrays_de_configuracao_nao_duplicam_valores_por_omissao()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Importacao:Extensoes:0"] = ".xlsx", ["Importacao:Extensoes:1"] = ".pdf",
            ["Veiculos:TiposImport:0"] = "Impus", ["Veiculos:TiposImport:1"] = "Novo", ["Veiculos:TiposImport:2"] = "Usado", ["Veiculos:TiposImport:3"] = "ImpTR",
        }).Build();

        var imp = cfg.GetSection("Importacao").Get<ImportacaoOptions>()!;
        var vei = cfg.GetSection("Veiculos").Get<VeiculoOptions>()!;

        Assert.Equal(new[] { ".xlsx", ".pdf" }, imp.Extensoes);
        Assert.Equal(new[] { "Impus", "Novo", "Usado", "ImpTR" }, vei.TiposImport);
    }
}
