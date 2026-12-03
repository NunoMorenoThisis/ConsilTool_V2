using ConsilTool.Application.Seguranca;
using ConsilTool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ConsilTool.Infrastructure.Identity;

/// <summary>Aplica migrações, cria os perfis e o administrador inicial (palavra-passe vem dos secrets).</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        await scope.ServiceProvider.GetRequiredService<ConsilDbContext>().Database.MigrateAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var p in Perfis.Todos)
            if (!await roles.RoleExistsAsync(p)) await roles.CreateAsync(new IdentityRole(p));

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var nome = cfg["Seed:AdminUser"] ?? "admin";
        var pw = cfg["Seed:AdminPassword"];
        if (await users.FindByNameAsync(nome) is not null) return;
        if (string.IsNullOrEmpty(pw)) { log.LogWarning("Sem Seed:AdminPassword nos secrets: administrador inicial não criado."); return; }

        var admin = new ApplicationUser { UserName = nome, Nome = "Administrador", Ativo = true, DeveMudarPassword = true };
        var r = await users.CreateAsync(admin, pw);
        if (r.Succeeded) await users.AddToRoleAsync(admin, Perfis.Administrador);
        else log.LogError("Falha ao criar o administrador inicial: {Erros}", string.Join("; ", r.Errors.Select(e => e.Description)));
    }
}
