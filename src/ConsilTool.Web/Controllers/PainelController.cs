using ConsilTool.Application.Seguranca;
using ConsilTool.Application.Veiculos;
using ConsilTool.Domain.Enums;
using ConsilTool.Infrastructure.Identity;
using ConsilTool.Web.ViewModels;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConsilTool.Web.Controllers;

public class PainelController(VeiculoService veiculos, ConsilTool.Application.Abstractions.IImportacaoErroRepository erros, UserManager<ApplicationUser> um) : Controller
{
    private IEnumerable<string> Perfis => User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(r => r.Value);

    // Painel inicial: visível a todos; cada bloco só aparece se o perfil tiver a opção correspondente
    public async Task<IActionResult> Index()
    {
        var vm = new PainelVm
        {
            VerVeiculos = AppPermissions.Tem(Perfis, Opcao.Veiculos),
            VerFerramentas = AppPermissions.Tem(Perfis, Opcao.Ferramentas),
            VerIA = AppPermissions.Tem(Perfis, Opcao.InteligenciaArtificial),
        };
        if (vm.VerVeiculos)
        {
            var c = await veiculos.ContagensAsync();   // um GROUP BY indexado, rápido mesmo com muitos veículos
            int N(EstadoVeiculo e) => c.GetValueOrDefault(e);
            vm.Importados = N(EstadoVeiculo.Importado);
            vm.Rejeitados = N(EstadoVeiculo.Rejeitado);
            vm.PorImportar = N(EstadoVeiculo.PorValidar) + N(EstadoVeiculo.Validado) + N(EstadoVeiculo.ComErro);
            vm.UltimosErros = await erros.UltimosAsync(5);
        }
        if (vm.VerFerramentas) vm.Utilizadores = await um.Users.CountAsync();
        return View(vm);
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IActionResult Erro() => View(Tuple.Create(HttpContext.TraceIdentifier));
}
