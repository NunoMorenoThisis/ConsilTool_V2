using ConsilTool.Application.Abstractions;
using ConsilTool.Infrastructure.EmpWeb;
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
        return s;
    }
}
