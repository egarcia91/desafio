using System.Collections.Concurrent;
using Banco.Infrastructure.Bcra;
using Banco.Infrastructure.Persistence;
using Banco.Tests.Soporte;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace Banco.Tests.Api;

/// <summary>
/// Levanta la API completa en memoria, con una base SQLite temporal creada por los mismos
/// scripts que se entregan, y con la red del BCRA reemplazada.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SinkEnMemoria _sink = new();
    private readonly string _carpeta = Directory.CreateTempSubdirectory("banco-tests-").FullName;

    public BcraFalso Bcra { get; } = new();
    public ConcurrentQueue<LogEvent> Logs => _sink.Eventos;

    // Sin pool: si no, el archivo queda abierto y en Windows no se puede borrar al terminar.
    public string ConnectionString => $"Data Source={Path.Combine(_carpeta, "test.db")};Pooling=False";

    public async Task<HttpClient> CrearClienteAsync(bool conBase = true)
    {
        var cliente = CreateClient();
        if (conBase)
            await InicializarBaseAsync();
        return cliente;
    }

    public Task InicializarBaseAsync() =>
        Services.GetRequiredService<DatabaseInitializer>()
            .EjecutarAsync(Path.Combine(AppContext.BaseDirectory, "database"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("DatabaseOptions:ConnectionString", ConnectionString);
        builder.UseSetting("BcraOptions:BaseAddress", "https://bcra.test/");
        builder.UseSetting("BcraOptions:RetryCount", "0");
        builder.UseSetting("BcraOptions:CircuitBreakerFailures", "2");
        builder.UseSetting("CacheOptions:BcraExpirationSeconds", "60");
        builder.UseSetting("Serilog:WriteTo:1:Args:path", Path.Combine(_carpeta, "banco-.log"));

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(_sink);
            services.AddHttpClient(BcraServiceCollectionExtensions.NombreCliente)
                .ConfigurePrimaryHttpMessageHandler(() => Bcra);
        });
    }

    /// <summary>Se llama después de Dispose, cuando el host ya soltó la base y el archivo de log.</summary>
    public void BorrarArchivos() => Directory.Delete(_carpeta, recursive: true);

    private sealed class SinkEnMemoria : ILogEventSink
    {
        public ConcurrentQueue<LogEvent> Eventos { get; } = [];

        public void Emit(LogEvent logEvent) => Eventos.Enqueue(logEvent);
    }
}
