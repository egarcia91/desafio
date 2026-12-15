using Banco.Application.Clientes;
using Banco.Application.Common;
using Banco.Application.Cuentas;
using Banco.Application.Situacion;
using Banco.Domain.Clientes;
using Banco.Domain.Cuentas;
using Banco.Domain.Situacion;
using Banco.Tests.Soporte;
using Moq;

namespace Banco.Tests.Application;

public class ServiciosTests
{
    private readonly Mock<IClienteRepository> _clientes = new();
    private readonly Mock<ICuentaRepository> _cuentas = new();
    private readonly Mock<ISituacionCrediticiaProvider> _situaciones = new();

    [Fact]
    public async Task Cliente_combina_cuentas_y_situacion()
    {
        _clientes.Setup(r => r.ObtenerPorCuitAsync(Cuits.Ana, default))
            .ReturnsAsync(new Cliente(2, "Ana", "Prueba", Cuits.Ana.Valor));
        _cuentas.Setup(r => r.ListarPorClienteAsync(2, default))
            .ReturnsAsync([new Cuenta(7, 2, "000200000001", "0085", 100.50m)]);
        _situaciones.Setup(p => p.ObtenerAsync(Cuits.Ana, default)).ReturnsAsync(new ConsultaSituacion(
            EstadoConsulta.Disponible,
            new SituacionCrediticia("PRUEBA ANA", [new PeriodoDeuda("202610", [new DeudaEntidad("BANCO A", 2, 10, 40)])]),
            DateTimeOffset.UnixEpoch));

        var cliente = await new ClienteService(_clientes.Object, _cuentas.Object, _situaciones.Object)
            .ObtenerAsync(Cuits.Ana, default);

        Assert.NotNull(cliente);
        Assert.Equal(100.50m, Assert.Single(cliente.Cuentas).Saldo);
        Assert.Equal(2, cliente.SituacionBcra.PeorSituacion);
        Assert.Equal("Riesgo bajo / con seguimiento especial", cliente.SituacionBcra.Descripcion);
        Assert.Equal("BANCO A", Assert.Single(cliente.SituacionBcra.Deudas).Entidad);
    }

    [Fact]
    public async Task Si_no_es_cliente_no_se_consulta_al_bcra()
    {
        var cliente = await new ClienteService(_clientes.Object, _cuentas.Object, _situaciones.Object)
            .ObtenerAsync(Cuits.Ana, default);

        Assert.Null(cliente);
        _situaciones.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, CuentaService.TamanoMaximo + 1)]
    public async Task Cuenta_rechaza_paginacion_fuera_de_rango(int pagina, int tamano) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new CuentaService(_cuentas.Object).ObtenerAsync(1, pagina, tamano, default));

    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    public void Pagina_calcula_el_total_de_paginas(int total, int tamano, int esperado) =>
        Assert.Equal(esperado, new Pagina<int>([], 1, tamano, total).TotalPaginas);

    [Theory]
    [InlineData("/api/clientes/27000000022?x=1", "/api/clientes/27******022?x=1")]
    [InlineData("27-00000002-2", "27******02-2")]
    [InlineData("cuenta 000200000001", "cuenta 000200000001")] // 12 dígitos: no es un CUIT
    public void Enmascara_los_cuit_en_los_logs(string texto, string esperado) =>
        Assert.Equal(esperado, DatosSensibles.EnmascararCuit(texto));
}
