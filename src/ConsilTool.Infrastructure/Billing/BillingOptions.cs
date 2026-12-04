namespace ConsilTool.Infrastructure.Billing;

/// <summary>
/// Destino e mapeamento do envio para a faturação, TUDO em configuração (secção "Billing").
/// Nos mapeamentos, um valor "{Nome}" vem do veículo/contexto; qualquer outro valor é uma constante.
/// Fontes disponíveis: Matricula, MatriculaAnterior, Vin, CodMarca, CodModelo, Km, TipoImport, Utilizador, Agora,
/// Exercicio, Seccao, AplicacaoOrigem, IntNumero, StrNumero, Chave, CodEstadoInicial, Iva2Mao.
/// </summary>
public class BillingOptions
{
    public const string Secao = "Billing";
    public string Schema { get; set; } = "dbo";
    public string TabelaViaturas { get; set; } = "Tbl_Aut_Viaturas";
    public string TabelaProcessos { get; set; } = "Mov_Std_Processos";
    public string TabelaNumeradores { get; set; } = "Tbl_Numeradores";
    public string TabelaTiposProcessos { get; set; } = "Tbl_Aut_TiposProcessos";
    public int TipoNumerador { get; set; } = 17;
    public string Seccao { get; set; } = "1";
    public string AplicacaoOrigem { get; set; } = "STDP";
    public int DigitosAno { get; set; } = 2;           // strNumero = últimos 2 dígitos do ano + número com 4 dígitos
    public int DigitosNumero { get; set; } = 4;
    public Dictionary<string, string> CamposViatura { get; set; } = new();
    public Dictionary<string, string> CamposProcesso { get; set; } = new();
}
