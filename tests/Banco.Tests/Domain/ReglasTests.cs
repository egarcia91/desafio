using Banco.Domain.Cuentas;
using Banco.Domain.Situacion;

namespace Banco.Tests.Domain;

public class ReglasTests
{
    [Fact]
    public void Resume_solo_el_ultimo_periodo_aunque_vengan_desordenados()
    {
        var situacion = new SituacionCrediticia("X",
        [
            new PeriodoDeuda("202512", [new DeudaEntidad("A", 5, 9000, 400)]),
            new PeriodoDeuda("202602", [new DeudaEntidad("A", 1, 100, 0), new DeudaEntidad("B", 3, 50.5m, 95)]),
            new PeriodoDeuda("202601", [new DeudaEntidad("A", 4, 8000, 200)])
        ]);

        Assert.Equal("202602", situacion.UltimoPeriodo?.Codigo);
        Assert.Equal(3, situacion.PeorSituacion);
        Assert.Equal(150.5m, situacion.DeudaTotalEnMiles);
    }

    [Fact]
    public void Sin_periodos_no_hay_situacion_ni_deuda()
    {
        var situacion = new SituacionCrediticia("X", []);

        Assert.Null(situacion.UltimoPeriodo);
        Assert.Null(situacion.PeorSituacion);
        Assert.Equal(0, situacion.DeudaTotalEnMiles);
    }

    [Theory]
    [InlineData(1, "Normal")]
    [InlineData(5, "Irrecuperable")]
    [InlineData(99, "Sin clasificar")]
    public void Describe_la_clasificacion(int codigo, string esperado) =>
        Assert.Equal(esperado, ClasificacionDeudor.Describir(codigo));

    [Theory]
    [InlineData(10.5, Naturaleza.Credito)]
    [InlineData(-10.5, Naturaleza.Debito)]
    public void El_signo_del_importe_define_la_naturaleza(decimal importe, Naturaleza esperada) =>
        Assert.Equal(esperada, new Movimiento(1, 1, DateTime.Today, "T", "D", importe).Naturaleza);
}
