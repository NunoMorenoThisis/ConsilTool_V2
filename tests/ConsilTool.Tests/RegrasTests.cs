using ConsilTool.Application.Seguranca;
using ConsilTool.Domain.Rules;

namespace ConsilTool.Tests;

public class RegrasTests
{
    [Theory]
    [InlineData("VF3CC8HZ0KT123456", true)]
    [InlineData("vf3cc8hz0kt123456", true)]      // converte para maiúsculas
    [InlineData("VF3CC8HZ0KT12345", false)]      // 16 caracteres
    [InlineData("VF3CC8HZ0KT1234567", false)]    // 18 caracteres
    [InlineData("VF3CC8HZ0KT-23456", false)]     // símbolo
    [InlineData("VF3CC8HZ0KT 23456", false)]     // espaço
    [InlineData("", false)]
    public void Vin_valida(string vin, bool esperado) => Assert.Equal(esperado, Vin.EhValido(vin));

    [Fact] public void Vin_normaliza() => Assert.Equal("ABC", Vin.Normalizar(" abc "));
    [Fact] public void Vin_chave_ignora_espacos() => Assert.Equal("ABC123", Vin.ChaveComparacao("abc 123"));

    [Fact]
    public void Matricula_com_6_caracteres_mantem_se()
    {
        // 6 caracteres (ignorando hífenes) mantém-se tal como vem
        var (final, anterior) = Matricula.Resolver("AB-12-CD", "VF3CC8HZ0KT123456");
        Assert.Equal("AB-12-CD", final);
        Assert.Null(anterior);
    }

    [Fact]
    public void Matricula_longa_usa_fim_do_vin_e_guarda_original()
    {
        var (final, anterior) = Matricula.Resolver("1234567", "VF3CC8HZ0KT123456");
        Assert.Equal("123456", final);
        Assert.Equal("1234567", anterior);
    }

    [Fact]
    public void Matricula_pesquisa_ignora_hifenes_e_maiusculas() => Assert.Equal("AB12CD", Matricula.Normalizar("ab-12 cd"));

    [Fact]
    public void Gestor_nao_ve_ferramentas_nem_ia()
    {
        Assert.False(AppPermissions.Tem(Perfis.GestorVeiculos, Opcao.Ferramentas));
        Assert.False(AppPermissions.Tem(Perfis.GestorVeiculos, Opcao.InteligenciaArtificial));
        Assert.True(AppPermissions.Tem(Perfis.GestorVeiculos, Opcao.Equivalencias));
    }

    [Fact]
    public void Administrador_tem_todas_as_opcoes()
    {
        foreach (var o in Enum.GetValues<Opcao>()) Assert.True(AppPermissions.Tem(Perfis.Administrador, o));
    }
}
