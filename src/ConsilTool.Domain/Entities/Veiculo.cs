using ConsilTool.Domain.Enums;

namespace ConsilTool.Domain.Entities;

/// <summary>
/// Veículo na base da ConsilTool. Serve de staging (enquanto não é importado) e de registo final.
/// Para acrescentar campos novos basta juntar a propriedade aqui e à configuração EF.
/// </summary>
public class Veiculo
{
    public int Id { get; set; }

    // --- Dados do veículo ---
    public string Vin { get; set; } = "";                 // strNumChassis (17 alfanuméricos, maiúsculas)
    public string? CodMarca { get; set; }                 // strCodMarca (Tbl_Aut_Marcas)
    public string? DescMarca { get; set; }                // descrição guardada para listar sem consultar a Emp_WEB
    public string? CodModelo { get; set; }                // strCodModelo (Tbl_Aut_Modelos)
    public string? DescModelo { get; set; }
    public int Km { get; set; }                           // strKilometragem (0 por omissão)
    public string? TipoImport { get; set; }               // Impus, Novo, Usado, ImpTR
    public string Matricula { get; set; } = "";           // strMatricula = strChave
    public string? MatriculaAnterior { get; set; }        // matrícula original quando substituída pelo fim do VIN
    public string? Observacoes { get; set; }

    // --- Texto de origem (staging) ---
    public string? MarcaTexto { get; set; }               // marca tal como veio no ficheiro/texto/PDF
    public string? ModeloTexto { get; set; }              // modelo tal como veio (base das equivalências)
    public string? CamposIncertos { get; set; }           // campos que a IA não leu com certeza (ex.: "vin,matricula"), a amarelo
    public bool ModeloPorEquivalencia { get; set; }       // modelo escolhido por equivalência memorizada
    public string? Lote { get; set; }                     // identifica a importação (mesmo upload/colagem)

    // --- Estado e origem ---
    public EstadoVeiculo Estado { get; set; } = EstadoVeiculo.PorValidar;
    public bool Selecionado { get; set; }                 // "para importar"
    public string? MensagemErro { get; set; }             // resultado da última validação/importação
    public OrigemImportacao Origem { get; set; }
    public string? FicheiroOrigem { get; set; }           // PDF/Excel de origem
    public int? LinhaOrigem { get; set; }                 // linha do texto/Excel

    // --- Auditoria da linha ---
    public DateTime CriadoEm { get; set; }                // data de inserção nesta aplicação
    public string CriadoPor { get; set; } = "";
    public DateTime? AlteradoEm { get; set; }
    public string? AlteradoPor { get; set; }
    public DateTime? RejeitadoEm { get; set; }
    public string? RejeitadoPor { get; set; }
    public DateTime? ImportadoEm { get; set; }            // data de inserção na faturação
    public string? ImportadoPor { get; set; }
    public string? NumeroProcesso { get; set; }           // strNumero do processo criado na faturação

    // --- Viatura que já existe na faturação (mesmo VIN): não se insere a viatura, só se pode abrir um processo novo ---
    public string? ChaveFaturacaoExistente { get; set; }  // strChave da viatura existente em Tbl_Aut_Viaturas (null = não existe)
    public bool NovoProcessoConfirmado { get; set; }      // o utilizador confirmou "abrir novo processo" para esta viatura

    /// <summary>Estado da comparação com a Emp_WEB: não existe, existe parcialmente (só a marca) ou existe.</summary>
    public ComparacaoMarcaModelo Comparacao =>
        string.IsNullOrEmpty(CodMarca) ? ComparacaoMarcaModelo.NaoExiste
        : string.IsNullOrEmpty(CodModelo) ? ComparacaoMarcaModelo.Parcial : ComparacaoMarcaModelo.Existe;

    /// <summary>Em staging = ainda não foi enviado para a faturação.</summary>
    public bool PorImportar => Estado is EstadoVeiculo.PorValidar or EstadoVeiculo.Validado or EstadoVeiculo.ComErro;
}
