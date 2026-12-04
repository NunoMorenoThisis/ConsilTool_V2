namespace ConsilTool.Domain.Entities;

/// <summary>Correspondência memorizada: (marca, texto de origem normalizado) → modelo de Tbl_Aut_Modelos.</summary>
public class EquivalenciaModelo
{
    public int Id { get; set; }
    public string CodMarca { get; set; } = "";
    public string TextoOrigem { get; set; } = "";     // normalizado: sem acentos, maiúsculas, sem espaços a mais
    public string CodModelo { get; set; } = "";
    public string? DescModelo { get; set; }           // só para mostrar no ecrã
    public string CriadoPor { get; set; } = "";
    public DateTime CriadoEm { get; set; }
    public string? AlteradoPor { get; set; }
    public DateTime? AlteradoEm { get; set; }
}
