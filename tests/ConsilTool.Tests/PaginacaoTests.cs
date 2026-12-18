using ConsilTool.Application.Abstractions;
using Xunit;

public class PaginacaoTests
{
    // Só 10, 20 e 50 são aceites; tudo o resto (vazio, 0, 100, negativo) usa 20
    [Theory]
    [InlineData(null, 20)] [InlineData(10, 10)] [InlineData(20, 20)] [InlineData(50, 50)]
    [InlineData(0, 20)] [InlineData(15, 20)] [InlineData(100, 20)] [InlineData(-5, 20)]
    public void Tamanho_da_pagina_so_aceita_10_20_ou_50(int? pedido, int esperado) =>
        Assert.Equal(esperado, TamanhoPagina.Normalizar(pedido));
}
