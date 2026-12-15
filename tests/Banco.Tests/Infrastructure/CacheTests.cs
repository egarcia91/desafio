using Banco.Application.Situacion;
using Banco.Domain.Situacion;
using Banco.Infrastructure.Caching;
using Banco.Tests.Soporte;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Banco.Tests.Infrastructure;

public class CacheTests
{
    private static readonly SituacionCrediticia Dato = new("X", []);

    private readonly Mock<IBcraClient> _bcra = new();
    private readonly FakeTimeProvider _reloj = new();
    private readonly CachedSituacionCrediticiaProvider _provider;

    public CacheTests()
    {
        _bcra.Setup(b => b.ConsultarDeudasAsync(Cuits.Ana, It.IsAny<CancellationToken>())).ReturnsAsync(Dato);
        _provider = new CachedSituacionCrediticiaProvider(
            _bcra.Object,
            new MemoryCache(new MemoryCacheOptions()),
            new BloqueosPorCuit(),
            Options.Create(new CacheOptions { BcraExpirationSeconds = 60, BcraStaleSeconds = 600 }),
            _reloj,
            NullLogger<CachedSituacionCrediticiaProvider>.Instance);
    }

    [Fact]
    public async Task Segundo_request_del_mismo_cuit_no_llama_al_bcra()
    {
        var miss = await _provider.ObtenerAsync(Cuits.Ana, default);
        var hit = await _provider.ObtenerAsync(Cuits.Ana, default);

        Assert.Equal(EstadoConsulta.Disponible, miss.Estado);
        Assert.Equal(miss, hit);
        VerificarLlamadas(1);
    }

    [Fact]
    public async Task Cada_cuit_tiene_su_propia_entrada()
    {
        await _provider.ObtenerAsync(Cuits.Ana, default);
        var bruno = await _provider.ObtenerAsync(Cuits.Bruno, default);

        Assert.Equal(EstadoConsulta.SinDatos, bruno.Estado);
        _bcra.Verify(b => b.ConsultarDeudasAsync(Cuits.Bruno, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Vencida_la_expiracion_configurada_vuelve_a_consultar()
    {
        await _provider.ObtenerAsync(Cuits.Ana, default);

        _reloj.Advance(TimeSpan.FromSeconds(59));
        await _provider.ObtenerAsync(Cuits.Ana, default);
        VerificarLlamadas(1);

        _reloj.Advance(TimeSpan.FromSeconds(1));
        await _provider.ObtenerAsync(Cuits.Ana, default);
        VerificarLlamadas(2);
    }

    [Fact]
    public async Task Sin_datos_tambien_se_cachea()
    {
        await _provider.ObtenerAsync(Cuits.Bruno, default);
        await _provider.ObtenerAsync(Cuits.Bruno, default);

        _bcra.Verify(b => b.ConsultarDeudasAsync(Cuits.Bruno, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Requests_simultaneos_del_mismo_cuit_llaman_una_sola_vez()
    {
        var respuesta = new TaskCompletionSource<SituacionCrediticia?>();
        _bcra.Setup(b => b.ConsultarDeudasAsync(Cuits.Ana, It.IsAny<CancellationToken>())).Returns(respuesta.Task);

        var requests = Enumerable.Range(0, 10).Select(_ => _provider.ObtenerAsync(Cuits.Ana, default)).ToArray();
        respuesta.SetResult(Dato);
        await Task.WhenAll(requests);

        VerificarLlamadas(1);
    }

    [Fact]
    public async Task Si_el_bcra_falla_devuelve_el_dato_vencido_con_su_fecha_original()
    {
        var original = await _provider.ObtenerAsync(Cuits.Ana, default);
        HacerFallarAlBcra();
        _reloj.Advance(TimeSpan.FromSeconds(120));

        var fallback = await _provider.ObtenerAsync(Cuits.Ana, default);

        Assert.Equal(EstadoConsulta.Desactualizado, fallback.Estado);
        Assert.Same(Dato, fallback.Situacion);
        Assert.Equal(original.ConsultadoEn, fallback.ConsultadoEn);
    }

    [Fact]
    public async Task Si_el_bcra_falla_sin_dato_previo_lo_informa_y_no_cachea_la_falla()
    {
        HacerFallarAlBcra();

        Assert.Equal(EstadoConsulta.NoDisponible, (await _provider.ObtenerAsync(Cuits.Ana, default)).Estado);

        await _provider.ObtenerAsync(Cuits.Ana, default);
        VerificarLlamadas(2);
    }

    private void HacerFallarAlBcra() =>
        _bcra.Setup(b => b.ConsultarDeudasAsync(Cuits.Ana, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BcraNoDisponibleException("caído"));

    private void VerificarLlamadas(int cantidad) =>
        _bcra.Verify(b => b.ConsultarDeudasAsync(Cuits.Ana, It.IsAny<CancellationToken>()), Times.Exactly(cantidad));
}
