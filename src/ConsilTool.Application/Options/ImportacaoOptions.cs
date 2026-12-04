namespace ConsilTool.Application.Options;

/// <summary>Limites e retenção de ficheiros (secção "Importacao" do appsettings).</summary>
public class ImportacaoOptions
{
    public const string Secao = "Importacao";
    public int MaxFileSizeMb { get; set; } = 10;                       // tamanho máximo por ficheiro
    public int MaxFiles { get; set; } = 20;                            // ficheiros por lote
    private string[] _ext = { ".xlsx", ".pdf" };                       // só estas extensões
    public string[] Extensoes { get => _ext; set => _ext = value.Select(e => e.ToLowerInvariant()).Distinct().ToArray(); }   // sem repetições
    public int PdfRetentionDays { get; set; } = 0;                     // 0 = apagar logo; >0 = arquivar esse nº de dias
    public string PastaPdfs { get; set; } = "App_Data/pdfs";           // pasta com acesso restrito, fora de wwwroot
    public int MaxLinhasTexto { get; set; } = 500;                     // linhas máximas por texto colado
}
