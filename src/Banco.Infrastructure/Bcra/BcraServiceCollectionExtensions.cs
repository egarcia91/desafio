using Banco.Application.Situacion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;

namespace Banco.Infrastructure.Bcra;

public static class BcraServiceCollectionExtensions
{
    public const string NombreCliente = "Bcra";

    internal static IServiceCollection AddBcra(this IServiceCollection services)
    {
        services.AddOptions<BcraOptions>()
            .BindConfiguration(BcraOptions.Seccion)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<CircuitBreakerStateProvider>();
        services.AddTransient<CorrelationIdHandler>();
        services.AddTransient<BcraLoggingHandler>();

        var cliente = services.AddHttpClient<IBcraClient, BcraClient>(NombreCliente, (sp, http) =>
        {
            var opciones = sp.GetRequiredService<IOptions<BcraOptions>>().Value;
            http.BaseAddress = new Uri(opciones.BaseAddress);

            // Los tiempos los controla el pipeline. Este es solo un tope de seguridad, apenas mayor.
            http.Timeout = TimeSpan.FromSeconds(opciones.TotalTimeoutSeconds + 1);
        });

        // Los loggers por defecto escribirían la URL con el CUIT completo.
        cliente.RemoveAllLoggers();

        // El orden importa: de afuera hacia adentro.
        cliente.AddHttpMessageHandler<CorrelationIdHandler>();
        cliente.AddResilienceHandler("bcra", ConfigurarResiliencia);
        cliente.AddHttpMessageHandler<BcraLoggingHandler>();

        return services;
    }

    /// <summary>Timeout total > retry > circuit breaker > timeout por intento > HTTP.</summary>
    private static void ConfigurarResiliencia(
        ResiliencePipelineBuilder<HttpResponseMessage> pipeline, ResilienceHandlerContext contexto)
    {
        var opciones = contexto.ServiceProvider.GetRequiredService<IOptions<BcraOptions>>().Value;
        var logger = contexto.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Banco.Bcra.Resiliencia");

        pipeline.AddTimeout(TimeSpan.FromSeconds(opciones.TotalTimeoutSeconds));

        if (opciones.RetryCount > 0)
        {
            // Por defecto HttpRetryStrategyOptions solo reintenta fallas transitorias:
            // 5xx, 408, 429, errores de red y timeouts.
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = opciones.RetryCount,
                Delay = TimeSpan.FromMilliseconds(opciones.RetryBaseDelayMilliseconds),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = args =>
                {
                    logger.LogWarning("BCRA reintento {Intento} de {Maximo} en {Ms:0} ms: {Motivo}",
                        args.AttemptNumber + 1, opciones.RetryCount, args.RetryDelay.TotalMilliseconds,
                        Motivo(args.Outcome));
                    return default;
                }
            });
        }

        pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            // Abre cuando hubo al menos N intentos en la ventana y fallaron todos.
            FailureRatio = 1.0,
            MinimumThroughput = opciones.CircuitBreakerFailures,
            SamplingDuration = TimeSpan.FromSeconds(opciones.CircuitBreakerSamplingSeconds),
            BreakDuration = TimeSpan.FromSeconds(opciones.CircuitBreakerDurationSeconds),
            StateProvider = contexto.ServiceProvider.GetRequiredService<CircuitBreakerStateProvider>(),
            OnOpened = args =>
            {
                using var _ = AlcanceDelRequest(logger, args.Context);
                logger.LogError("BCRA circuito ABIERTO por {Segundos} s: {Motivo}",
                    args.BreakDuration.TotalSeconds, Motivo(args.Outcome));
                return default;
            },
            OnHalfOpened = args =>
            {
                using var _ = AlcanceDelRequest(logger, args.Context);
                logger.LogWarning("BCRA circuito SEMIABIERTO: se prueba con una llamada");
                return default;
            },
            OnClosed = args =>
            {
                using var _ = AlcanceDelRequest(logger, args.Context);
                logger.LogInformation("BCRA circuito CERRADO");
                return default;
            }
        });

        pipeline.AddTimeout(TimeSpan.FromSeconds(opciones.TimeoutSeconds));
    }

    /// <summary>
    /// Polly ejecuta los eventos del circuito con el contexto del primer request que lo usó, no con el
    /// del actual. Se toma el Correlation ID del header saliente para que el log quede en la traza correcta.
    /// </summary>
    private static IDisposable? AlcanceDelRequest(ILogger logger, ResilienceContext contexto)
    {
        var request = contexto.GetRequestMessage();
        return request is not null && request.Headers.TryGetValues(CorrelationIdHandler.Header, out var valores)
            ? logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = valores.First() })
            : null;
    }

    private static string Motivo(Outcome<HttpResponseMessage> resultado) =>
        resultado.Exception?.Message ?? $"HTTP {(int?)resultado.Result?.StatusCode}";
}
