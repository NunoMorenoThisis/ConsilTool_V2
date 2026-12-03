using ConsilTool.Domain.Entities;
using ConsilTool.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Infrastructure.Persistence;

/// <summary>Base de dados PRÓPRIA da ConsilTool (veículos/staging, utilizadores, auditoria). Nunca a Emp_WEB.</summary>
public class ConsilDbContext(DbContextOptions<ConsilDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Veiculo> Veiculos => Set<Veiculo>();
    public DbSet<AuditEntry> Auditoria => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Veiculo>(e =>
        {
            e.Property(x => x.Vin).HasMaxLength(17).IsRequired();
            e.Property(x => x.CodMarca).HasMaxLength(30);
            e.Property(x => x.DescMarca).HasMaxLength(50);
            e.Property(x => x.CodModelo).HasMaxLength(30);
            e.Property(x => x.DescModelo).HasMaxLength(50);
            e.Property(x => x.TipoImport).HasMaxLength(20);
            e.Property(x => x.Matricula).HasMaxLength(30).IsRequired();
            e.Property(x => x.MatriculaAnterior).HasMaxLength(50);
            e.Property(x => x.Observacoes).HasMaxLength(2000);   // teto físico; o limite configurável é validado na aplicação
            e.Property(x => x.MensagemErro).HasMaxLength(1000);
            e.Property(x => x.FicheiroOrigem).HasMaxLength(260);
            e.Property(x => x.CriadoPor).HasMaxLength(256);
            e.Property(x => x.AlteradoPor).HasMaxLength(256);
            e.Property(x => x.RejeitadoPor).HasMaxLength(256);
            e.Property(x => x.ImportadoPor).HasMaxLength(256);
            e.HasIndex(x => x.Vin).IsUnique();                   // VIN único na aplicação
            e.HasIndex(x => x.Matricula).IsUnique();             // a matrícula é a chave na faturação
            e.HasIndex(x => x.Estado);                           // contadores do painel eficientes
        });

        b.Entity<AuditEntry>(e =>
        {
            e.Property(x => x.Utilizador).HasMaxLength(256).IsRequired();
            e.Property(x => x.Accao).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.VeiculoId);
            e.HasIndex(x => x.Quando);
        });
    }
}
