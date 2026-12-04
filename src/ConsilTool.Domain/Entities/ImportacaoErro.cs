namespace ConsilTool.Domain.Entities;

/// <summary>Erro de uma viatura numa importação para a faturação; fica consultável mais tarde.</summary>
public class ImportacaoErro
{
    public long Id { get; set; }
    public Guid ExecucaoId { get; set; }              // agrupa as viaturas da mesma execução do botão Importar
    public DateTime Quando { get; set; }
    public string Utilizador { get; set; } = "";
    public int? VeiculoId { get; set; }
    public string Vin { get; set; } = "";
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string Mensagem { get; set; } = "";
}
