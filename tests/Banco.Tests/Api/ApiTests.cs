using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banco.Tests.Soporte;
using Microsoft.Data.Sqlite;

namespace Banco.Tests.Api;

public sealed class ApiTests : IDisposable
{
    private const string Header = "X-Correlation-ID";
    private readonly ApiFactory _api = new();

    public void Dispose()
    {
        _api.Dispose();
        _api.BorrarArchivos();
    }

    [Fact]
    public async Task Lista_los_clientes()
    {
        var http = await _api.CrearClienteAsync();

        var clientes = await http.GetFromJsonAsync<JsonElement>("/api/clientes");

        Assert.Equal(4, clientes.GetArrayLength());
        Assert.Equal(0, _api.Bcra.Llamadas);
    }

    [Fact]
    public async Task Devuelve_el_cliente_con_cuentas_y_situacion_y_la_segunda_vez_usa_el_cache()
    {
        var http = await _api.CrearClienteAsync();

        var cliente = await http.GetFromJsonAsync<JsonElement>($"/api/clientes/{Cuits.Ana}");
        await http.GetFromJsonAsync<JsonElement>("/api/clientes/27-00000002-2");

        Assert.Equal("Ana", cliente.GetProperty("nombre").GetString());
        Assert.Equal(2, cliente.GetProperty("cuentas").GetArrayLength());
        Assert.Equal("Disponible", cliente.GetProperty("situacionBcra").GetProperty("estado").GetString());
        Assert.Equal(3, cliente.GetProperty("situacionBcra").GetProperty("peorSituacion").GetInt32());
        Assert.Equal(1, _api.Bcra.Llamadas);
    }

    [Theory]
    [InlineData("/api/clientes/123", HttpStatusCode.BadRequest)]
    [InlineData("/api/clientes/27000000023", HttpStatusCode.BadRequest)]
    [InlineData("/api/clientes/20000000001", HttpStatusCode.NotFound)]
    [InlineData("/api/cuentas/999", HttpStatusCode.NotFound)]
    [InlineData("/api/cuentas/abc", HttpStatusCode.NotFound)]
    [InlineData("/api/cuentas/2?tamano=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/cuentas/2?pagina=abc", HttpStatusCode.BadRequest)]
    public async Task Los_errores_responden_problem_details(string url, HttpStatusCode esperado)
    {
        var http = await _api.CrearClienteAsync();

        var respuesta = await http.GetAsync(url);

        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, _api.Bcra.Llamadas);
    }

    [Fact]
    public async Task Devuelve_la_cuenta_con_movimientos_paginados_del_mas_reciente_al_mas_antiguo()
    {
        var http = await _api.CrearClienteAsync();

        var cuenta = await http.GetFromJsonAsync<JsonElement>("/api/cuentas/2?pagina=2&tamano=4");
        var movimientos = cuenta.GetProperty("movimientos");
        var items = movimientos.GetProperty("items").EnumerateArray().ToArray();

        Assert.Equal(931719.45m, cuenta.GetProperty("saldo").GetDecimal());
        Assert.Equal(6, movimientos.GetProperty("total").GetInt32());
        Assert.Equal(2, movimientos.GetProperty("totalPaginas").GetInt32());
        // Mezcla importes enteros y con decimales, que SQLite devuelve con tipos distintos.
        Assert.Equal([-87450.50m, 1850000.00m], items.Select(m => m.GetProperty("importe").GetDecimal()));
        Assert.Equal(["Debito", "Credito"], items.Select(m => m.GetProperty("naturaleza").GetString()));
    }

    [Fact]
    public async Task Con_el_bcra_caido_responde_los_datos_locales_y_el_health_muestra_el_circuito_abierto()
    {
        _api.Bcra.ResponderSiempre(HttpStatusCode.InternalServerError);
        var http = await _api.CrearClienteAsync();

        for (var i = 0; i < 3; i++)
        {
            var cliente = await http.GetFromJsonAsync<JsonElement>($"/api/clientes/{Cuits.Ana}");
            Assert.Equal(2, cliente.GetProperty("cuentas").GetArrayLength());
            Assert.Equal("NoDisponible", cliente.GetProperty("situacionBcra").GetProperty("estado").GetString());
        }

        Assert.Equal(2, _api.Bcra.Llamadas);

        var respuesta = await http.GetAsync("/health");
        var health = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Degraded", health.GetProperty("estado").GetString());
        Assert.Equal("Open", health.GetProperty("servicios").GetProperty("bcra")
            .GetProperty("datos").GetProperty("circuito").GetString());
    }

    [Fact]
    public async Task Health_responde_200_con_todo_bien_y_503_sin_base()
    {
        var http = await _api.CrearClienteAsync(conBase: false);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await http.GetAsync("/health")).StatusCode);

        await _api.InicializarBaseAsync();
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task El_correlation_id_recibido_llega_a_la_respuesta_al_bcra_y_a_cada_log()
    {
        var http = await _api.CrearClienteAsync();
        _api.Logs.Clear();
        http.DefaultRequestHeaders.Add(Header, "prueba-123");

        var respuesta = await http.GetAsync($"/api/clientes/{Cuits.Ana}");

        Assert.Equal("prueba-123", respuesta.Headers.GetValues(Header).Single());
        Assert.Equal("prueba-123", Assert.Single(_api.Bcra.CorrelationIds));

        var lineas = _api.Logs.ToArray();
        Assert.All(lineas, l => Assert.Equal("\"prueba-123\"", l.Properties["CorrelationId"].ToString()));

        var textos = lineas.Select(l => l.RenderMessage()).ToArray();
        foreach (var evento in new[] { "Request", "SQL", "Cache MISS", "BCRA request", "BCRA response", "Response" })
            Assert.Contains(textos, t => t.StartsWith(evento, StringComparison.Ordinal));
        Assert.DoesNotContain(textos, t => t.Contains(Cuits.Ana.Valor));
    }

    [Fact]
    public async Task La_apertura_del_circuito_se_loguea_con_el_correlation_id_del_request_que_la_provoco()
    {
        _api.Bcra.ResponderSiempre(HttpStatusCode.InternalServerError);
        var http = await _api.CrearClienteAsync();

        foreach (var id in new[] { "primero", "segundo" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/clientes/{Cuits.Ana}");
            request.Headers.Add(Header, id);
            await http.SendAsync(request);
        }

        var apertura = Assert.Single(_api.Logs, l => l.RenderMessage().Contains("circuito ABIERTO"));
        Assert.Equal("\"segundo\"", apertura.Properties["CorrelationId"].ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("id con espacios")]
    public async Task Sin_correlation_id_valido_genera_un_guid(string? recibido)
    {
        var http = await _api.CrearClienteAsync();
        if (recibido is not null)
            http.DefaultRequestHeaders.Add(Header, recibido);

        var respuesta = await http.GetAsync("/api/clientes");

        Assert.True(Guid.TryParse(respuesta.Headers.GetValues(Header).Single(), out _));
    }

    [Fact]
    public async Task Una_excepcion_responde_500_sin_detalles_internos_y_con_correlation_id()
    {
        var http = await _api.CrearClienteAsync(conBase: false); // sin base, la consulta falla
        http.DefaultRequestHeaders.Add(Header, "error-1");

        var respuesta = await http.GetAsync("/api/clientes");
        var cuerpo = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Equal("error-1", respuesta.Headers.GetValues(Header).Single());
        Assert.Contains("error-1", cuerpo);
        Assert.DoesNotContain("SQLite", cuerpo);
        Assert.Contains(_api.Logs, l => l.Exception is SqliteException
            && l.Properties["CorrelationId"].ToString() == "\"error-1\"");
    }

    [Fact]
    public async Task Los_scripts_son_idempotentes_y_el_saldo_coincide_con_los_movimientos()
    {
        await _api.CrearClienteAsync();
        var antes = await EscalarAsync("SELECT COUNT(*) FROM Movimientos");

        await _api.InicializarBaseAsync();

        Assert.Equal(antes, await EscalarAsync("SELECT COUNT(*) FROM Movimientos"));
        Assert.Equal(0L, await EscalarAsync("""
            SELECT COUNT(*) FROM Cuentas c
            WHERE ROUND(c.saldo - (SELECT SUM(m.importe) FROM Movimientos m WHERE m.idCuenta = c.id), 2) <> 0
            """));
    }

    private async Task<object?> EscalarAsync(string sql)
    {
        await using var conexion = new SqliteConnection(_api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        return await comando.ExecuteScalarAsync();
    }
}
