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
    public DbSet<EquivalenciaModelo> Equivalencias => Set<EquivalenciaModelo>();
    public DbSet<ImportacaoErro> ImportacaoErros => Set<ImportacaoErro>();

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
            e.Property(x => x.MensagemErro).HasMaxLength(2000);
            e.Property(x => x.MarcaTexto).HasMaxLength(100);
            e.Property(x => x.ModeloTexto).HasMaxLength(200);
            e.Property(x => x.CamposIncertos).HasMaxLength(100);
            e.Property(x => x.Lote).HasMaxLength(40);
            e.Property(x => x.NumeroProcesso).HasMaxLength(20);
            e.Property(x => x.ChaveFaturacaoExistente).HasMaxLength(60);
            e.Property(x => x.FicheiroOrigem).HasMaxLength(260);
            e.Property(x => x.CriadoPor).HasMaxLength(256);
            e.Property(x => x.AlteradoPor).HasMaxLength(256);
            e.Property(x => x.RejeitadoPor).HasMaxLength(256);
            e.Property(x => x.ImportadoPor).HasMaxLength(256);
            e.HasIndex(x => x.Vin).IsUnique();                   // VIN único na aplicação
            // A matrícula é a chave na faturação, mas em staging pode haver conflitos que o operador resolve no ecrã de validação;
            // por isso o índice não é único (a unicidade é verificada pela aplicação antes de enviar).
            e.HasIndex(x => x.Matricula);
            e.HasIndex(x => x.Lote);
            e.HasIndex(x => x.Estado);                           // contadores do painel eficientes
        });

        b.Entity<EquivalenciaModelo>(e =>
        {
            e.Property(x => x.CodMarca).HasMaxLength(30).IsRequired();
            e.Property(x => x.TextoOrigem).HasMaxLength(200).IsRequired();
            e.Property(x => x.CodModelo).HasMaxLength(30).IsRequired();
            e.Property(x => x.DescModelo).HasMaxLength(50);
            e.Property(x => x.CriadoPor).HasMaxLength(256);
            e.Property(x => x.AlteradoPor).HasMaxLength(256);
            e.HasIndex(x => new { x.CodMarca, x.TextoOrigem }).IsUnique();   // uma equivalência por marca e texto
        });

        b.Entity<ImportacaoErro>(e =>
        {
            e.Property(x => x.Utilizador).HasMaxLength(256);
            e.Property(x => x.Vin).HasMaxLength(30);
            e.Property(x => x.Marca).HasMaxLength(100);
            e.Property(x => x.Modelo).HasMaxLength(200);
            e.Property(x => x.Mensagem).HasMaxLength(2000);
            e.HasIndex(x => x.ExecucaoId);
            e.HasIndex(x => x.Quando);
        });

        b.Entity<AuditEntry>(e =>
        {
            e.Property(x => x.Utilizador).HasMaxLength(256).IsRequired();
            e.Property(x => x.Accao).HasMaxLength(60).IsRequired();
            e.Property(x => x.Detalhe).HasMaxLength(4000);
            e.HasIndex(x => x.VeiculoId);
            e.HasIndex(x => x.Quando);
        });
    }
}
