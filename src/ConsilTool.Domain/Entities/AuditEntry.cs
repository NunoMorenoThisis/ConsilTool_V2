namespace ConsilTool.Domain.Entities;

/// <summary>
/// Registo de auditoria só de inserção. Quando tem VeiculoId, é também a linha do tempo (histórico) da viatura.
/// </summary>
public class AuditEntry
{
    public long Id { get; set; }
    public DateTime Quando { get; set; }
    public string Utilizador { get; set; } = "";
    public string Accao { get; set; } = "";               // ex.: Login, VeiculoCriado, VeiculoEditado
    public int? VeiculoId { get; set; }
    public string? Detalhe { get; set; }                  // texto livre ou JSON (valor anterior → novo)
}
