using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Infrastructure.Ai;
using ConsilTool.Infrastructure.Ai.Chat;
using ConsilTool.Infrastructure.Billing;
using ConsilTool.Infrastructure.EmpWeb;
using ConsilTool.Infrastructure.Files;
using Microsoft.Extensions.Options;
using ConsilTool.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConsilTool.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Regista o acesso a dados (base própria + leitura da Emp_WEB).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration cfg)
    {
        s.AddDbContext<ConsilDbContext>(o => o.UseSqlServer(cfg.GetConnectionString("ConsilTool")));
        s.AddScoped<IVeiculoRepository, VeiculoRepository>();
        s.AddScoped<IAuditService, AuditService>();
        s.AddScoped<IEmpWebReader, EmpWebReader>();
        s.AddScoped<IEquivalenciaRepository, EquivalenciaRepository>();
        s.AddScoped<IImportacaoErroRepository, ImportacaoErroRepository>();
        s.AddScoped<IBillingSender, BillingSender>();
        // Chat de IA: ferramentas fixas de leitura, ligações só de leitura (ChatConsilTool / ChatEmpWeb)
        s.AddSingleton<ChatLigacoes>();
        s.AddSingleton<ChatTool, PesquisarVeiculosTool>(); s.AddSingleton<ChatTool, ContarVeiculosTool>(); s.AddSingleton<ChatTool, ErrosImportacaoTool>();
        s.AddSingleton<ChatTool, HistoricoVeiculoTool>(); s.AddSingleton<ChatTool, EquivalenciasTool>();
        s.AddSingleton<ChatTool, ViaturasFaturacaoTool>(); s.AddSingleton<ChatTool, ProcessosFaturacaoTool>(); s.AddSingleton<ChatTool, NumeradoresFaturacaoTool>();
        s.AddSingleton<ChatTool, MarcasModelosFaturacaoTool>(); s.AddSingleton<ChatTool, TiposProcessoFaturacaoTool>();
        s.AddSingleton<ChatTool, SqlFaturacaoTool>(); s.AddSingleton<ChatTool, SqlConsilToolTool>();   // SELECT livre só de leitura (validado)
        s.AddHttpClient<IChatService, ChatService>((sp, c) =>
            c.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<AiOptions>>().Value.TimeoutSeconds));
        s.AddSingleton<IExcelReader, ExcelReader>();
        s.AddSingleton<IExcelWriter, XlsxWriter>();
        s.Configure<BillingOptions>(cfg.GetSection(BillingOptions.Secao));
        s.Configure<AiOptions>(cfg.GetSection(AiOptions.Secao));
        // Cliente HTTP da IA, com limite de tempo configurável
        s.AddHttpClient<IExtractionService, ClaudeExtractionService>((sp, c) =>
            c.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<AiOptions>>().Value.TimeoutSeconds));
        return s;
    }
}
