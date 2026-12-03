using System.Globalization;
using ConsilTool.Application.Abstractions;
using ConsilTool.Application.Options;
using ConsilTool.Application.Seguranca;
using ConsilTool.Application.Veiculos;
using ConsilTool.Infrastructure;
using ConsilTool.Infrastructure.Identity;
using ConsilTool.Infrastructure.Persistence;
using ConsilTool.Web.Middleware;
using ConsilTool.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logs para ficheiro (rotação diária) e consola
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console().WriteTo.File("logs/consiltool-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 60));

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<VeiculoOptions>(builder.Configuration.GetSection(VeiculoOptions.Secao));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<VeiculoService>();

// Identity: política de palavras-passe e bloqueio configuráveis
var pol = builder.Configuration.GetSection("PasswordPolicy");
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = pol.GetValue("RequiredLength", 10);
    o.Password.RequireDigit = pol.GetValue("RequireDigit", true);
    o.Password.RequireLowercase = pol.GetValue("RequireLowercase", true);
    o.Password.RequireUppercase = pol.GetValue("RequireUppercase", true);
    o.Password.RequireNonAlphanumeric = pol.GetValue("RequireNonAlphanumeric", false);
    o.Lockout.MaxFailedAccessAttempts = pol.GetValue("MaxFailedAttempts", 5);
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(pol.GetValue("LockoutMinutes", 15));
    o.Lockout.AllowedForNewUsers = true;
    o.User.RequireUniqueEmail = false;
})
.AddEntityFrameworkStores<ConsilDbContext>()
.AddErrorDescriber<PortugueseIdentityErrorDescriber>()
.AddClaimsPrincipalFactory<AppClaimsFactory>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Conta/Login";
    o.AccessDeniedPath = "/Conta/AcessoNegado";
    o.Cookie.HttpOnly = true;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});
// Revalida a sessão ao fim de 1 minuto: utilizadores desativados perdem o acesso quase de imediato
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// Autorização: tudo exige login; cada opção de menu tem a sua política, ligada ao AppPermissions
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    foreach (var op in Enum.GetValues<Opcao>())
        o.AddPolicy(AppPermissions.Politica(op), p => p.RequireAssertion(c =>
            AppPermissions.Tem(c.User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(r => r.Value), op)));
});

builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

// Interface em português de Portugal
var pt = new CultureInfo("pt-PT");
CultureInfo.DefaultThreadCurrentCulture = pt; CultureInfo.DefaultThreadCurrentUICulture = pt;
app.UseRequestLocalization(new RequestLocalizationOptions().SetDefaultCulture("pt-PT").AddSupportedCultures("pt-PT").AddSupportedUICultures("pt-PT"));

if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Painel/Erro"); app.UseHsts(); }
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<ForcePasswordChangeMiddleware>();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Painel}/{action=Index}/{id?}");

await DbSeeder.SeedAsync(app.Services);   // migrações + perfis + admin inicial
app.Run();
