using System.Net;
using Banco.Application.Situacion;
using Banco.Infrastructure;
using Banco.Infrastructure.Bcra;
using Banco.Tests.Soporte;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;

namespace Banco.Tests.Infrastructure;

/// <summary>Prueba el pipeline real, armado por AddInfrastructure, con la red reemplazada.</summary>
public sealed class ResilienciaTests : IDisposable
{
    private readonly BcraFalso _bcra = new();
    private ServiceProvider? _servicios;

    public void Dispose() => _servicios?.Dispose();

    [Fact]
    public async Task Mapea_la_respuesta_del_bcra()
    {
        var situacion = await Cliente().ConsultarDeudasAsync(Cuits.Ana, default);

        Assert.NotNull(situacion);
        Assert.Equal("EMPRESA DE PRUEBA", situacion.Denominacion);
        Assert.Equal(3, situacion.PeorSituacion);
        Assert.Equal(1750.5m, situacion.DeudaTotalEnMiles);
    }

    [Fact]
    public async Task Reintenta_una_falla_transitoria_y_se_recupera()
    {
        _bcra.Responder = (n, _) => Task.FromResult(
            n < 3 ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : BcraFalso.Ok());

        Assert.NotNull(await Cliente(reintentos: 2).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(3, _bcra.Llamadas);
    }

    [Fact]
    public async Task Agotados_los_reintentos_informa_que_no_esta_disponible()
    {
        _bcra.Responder = (_, _) => throw new HttpRequestException("sin red");

        await Assert.ThrowsAsync<BcraNoDisponibleException>(
            () => Cliente(reintentos: 2).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(3, _bcra.Llamadas);
    }

    [Fact]
    public async Task No_reintenta_un_404_porque_significa_sin_datos()
    {
        _bcra.ResponderSiempre(HttpStatusCode.NotFound);

        Assert.Null(await Cliente(reintentos: 2).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(1, _bcra.Llamadas);
    }

    [Fact]
    public async Task No_reintenta_un_400_porque_volveria_a_fallar()
    {
        _bcra.ResponderSiempre(HttpStatusCode.BadRequest);

        await Assert.ThrowsAsync<BcraNoDisponibleException>(
            () => Cliente(reintentos: 2).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(1, _bcra.Llamadas);
    }

    [Theory]
    [InlineData("<html>mantenimiento</html>")]
    [InlineData("{}")]
    public async Task Una_respuesta_200_ilegible_se_trata_como_falla(string cuerpo)
    {
        _bcra.Responder = (_, _) => Task.FromResult(BcraFalso.Ok(cuerpo));

        await Assert.ThrowsAsync<BcraNoDisponibleException>(
            () => Cliente().ConsultarDeudasAsync(Cuits.Ana, default));
    }

    [Fact]
    public async Task Corta_cada_intento_al_vencer_su_timeout_y_reintenta()
    {
        _bcra.Responder = async (n, ct) =>
        {
            if (n == 1)
                await Task.Delay(Timeout.Infinite, ct);
            return BcraFalso.Ok();
        };

        Assert.NotNull(await Cliente(reintentos: 1).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(2, _bcra.Llamadas);
    }

    [Fact]
    public async Task El_timeout_total_acota_la_suma_de_los_intentos()
    {
        _bcra.Responder = async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return BcraFalso.Ok();
        };

        // Sin el tope total serían 6 intentos de 1 segundo.
        await Assert.ThrowsAsync<BcraNoDisponibleException>(
            () => Cliente(reintentos: 5, timeoutTotal: 2).ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.InRange(_bcra.Llamadas, 1, 3);
    }

    [Fact]
    public async Task Si_el_usuario_cancela_no_se_confunde_con_una_falla_del_bcra()
    {
        using var cancelacion = new CancellationTokenSource();
        _bcra.Responder = async (_, ct) =>
        {
            await cancelacion.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return BcraFalso.Ok();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Cliente().ConsultarDeudasAsync(Cuits.Ana, cancelacion.Token));
    }

    [Fact]
    public async Task El_circuito_abre_tras_los_fallos_configurados_deja_de_llamar_y_se_recupera()
    {
        _bcra.ResponderSiempre(HttpStatusCode.InternalServerError);
        var cliente = Cliente(fallosCircuito: 3);
        var circuito = _servicios!.GetRequiredService<CircuitBreakerStateProvider>();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(CircuitState.Closed, circuito.CircuitState);
            await Assert.ThrowsAsync<BcraNoDisponibleException>(() => cliente.ConsultarDeudasAsync(Cuits.Ana, default));
        }

        Assert.Equal(CircuitState.Open, circuito.CircuitState);

        var ex = await Assert.ThrowsAsync<BcraNoDisponibleException>(
            () => cliente.ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.IsAssignableFrom<BrokenCircuitException>(ex.InnerException);
        Assert.Equal(3, _bcra.Llamadas);

        // Pasado el período configurado (1 s) prueba de nuevo y, si responde bien, cierra.
        _bcra.Responder = (_, _) => Task.FromResult(BcraFalso.Ok());
        await Task.Delay(TimeSpan.FromSeconds(1.2));

        Assert.NotNull(await cliente.ConsultarDeudasAsync(Cuits.Ana, default));
        Assert.Equal(CircuitState.Closed, circuito.CircuitState);
    }

    [Theory]
    [InlineData("BcraOptions:BaseAddress", "https://bcra.test")] // falta la barra final
    [InlineData("BcraOptions:BaseAddress", "")]
    [InlineData("BcraOptions:TotalTimeoutSeconds", "2")] // menor que el timeout por intento
    [InlineData("BcraOptions:CircuitBreakerFailures", "0")]
    public void La_configuracion_invalida_se_rechaza(string clave, string valor)
    {
        _servicios = Construir(new() { ["BcraOptions:BaseAddress"] = "https://bcra.test/", [clave] = valor });

        Assert.Throws<OptionsValidationException>(
            () => _servicios.GetRequiredService<IOptions<BcraOptions>>().Value);
    }

    private IBcraClient Cliente(int reintentos = 0, int timeoutTotal = 10, int fallosCircuito = 50)
    {
        _servicios = Construir(new()
        {
            ["BcraOptions:BaseAddress"] = "https://bcra.test/",
            ["BcraOptions:TimeoutSeconds"] = "1",
            ["BcraOptions:TotalTimeoutSeconds"] = timeoutTotal.ToString(),
            ["BcraOptions:RetryCount"] = reintentos.ToString(),
            ["BcraOptions:RetryBaseDelayMilliseconds"] = "1",
            ["BcraOptions:CircuitBreakerFailures"] = fallosCircuito.ToString(),
            ["BcraOptions:CircuitBreakerDurationSeconds"] = "1"
        });
        return _servicios.GetRequiredService<IBcraClient>();
    }

    private ServiceProvider Construir(Dictionary<string, string?> configuracion)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuracion).Build());
        services.AddInfrastructure();
        services.AddHttpClient(BcraServiceCollectionExtensions.NombreCliente)
            .ConfigurePrimaryHttpMessageHandler(() => _bcra);
        return services.BuildServiceProvider();
    }
}
