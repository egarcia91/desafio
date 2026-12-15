using System.ComponentModel.DataAnnotations;

namespace Banco.Infrastructure.Bcra;

public sealed class BcraOptions : IValidatableObject
{
    public const string Seccion = "BcraOptions";

    [Required, Url]
    public string BaseAddress { get; init; } = "";

    /// <summary>Tiempo máximo de cada intento.</summary>
    [Range(1, 60)]
    public int TimeoutSeconds { get; init; } = 5;

    /// <summary>Tiempo máximo de la consulta completa, con todos los reintentos y sus esperas.</summary>
    [Range(1, 300)]
    public int TotalTimeoutSeconds { get; init; } = 12;

    /// <summary>Reintentos después del primer intento. Con 0 no se reintenta.</summary>
    [Range(0, 5)]
    public int RetryCount { get; init; } = 2;

    /// <summary>Espera base entre reintentos. Crece de forma exponencial y con jitter.</summary>
    [Range(1, 10_000)]
    public int RetryBaseDelayMilliseconds { get; init; } = 200;

    /// <summary>Intentos fallidos dentro de la ventana de muestreo que abren el circuito.</summary>
    [Range(2, 100)]
    public int CircuitBreakerFailures { get; init; } = 5;

    /// <summary>Cuánto tiempo queda abierto el circuito antes de probar de nuevo.</summary>
    [Range(1, 3600)]
    public int CircuitBreakerDurationSeconds { get; init; } = 30;

    /// <summary>Ventana en la que se cuentan los fallos.</summary>
    [Range(1, 3600)]
    public int CircuitBreakerSamplingSeconds { get; init; } = 60;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TotalTimeoutSeconds < TimeoutSeconds)
            yield return new ValidationResult(
                $"{nameof(TotalTimeoutSeconds)} no puede ser menor que {nameof(TimeoutSeconds)}.");

        // Uri descarta el último segmento de la base si no termina en barra.
        if (!BaseAddress.EndsWith('/'))
            yield return new ValidationResult($"{nameof(BaseAddress)} debe terminar en '/'.");
    }
}
