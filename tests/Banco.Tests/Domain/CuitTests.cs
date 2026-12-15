using Banco.Domain.Clientes;

namespace Banco.Tests.Domain;

public class CuitTests
{
    [Theory]
    [InlineData("30500010912")]
    [InlineData("30-50001091-2")]
    [InlineData(" 27000000022 ")]
    public void Acepta_cuit_valido_y_lo_normaliza(string texto)
    {
        Assert.True(Cuit.TryParse(texto, out var cuit));
        Assert.Equal(11, cuit.Valor.Length);
        Assert.DoesNotContain("-", cuit.Valor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("3050001091")]
    [InlineData("305000109122")]
    [InlineData("3050001091A")]
    [InlineData("30500010913")] // dígito verificador incorrecto
    public void Rechaza_cuit_invalido(string? texto) => Assert.False(Cuit.TryParse(texto, out _));
}
