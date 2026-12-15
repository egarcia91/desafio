using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly.CircuitBreaker;

namespace Banco.Infrastructure.Bcra;

/// <summary>
/// Informa el estado del circuito sin llamar al BCRA: un health check frecuente no debe golpear
/// una dependencia externa. Con el circuito abierto la API sigue respondiendo, por eso es Degraded.
/// </summary>
public sealed class BcraHealthCheck(CircuitBreakerStateProvider circuito) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var estado = circuito.CircuitState;
        var datos = new Dictionary<string, object> { ["circuito"] = estado.ToString() };

        return Task.FromResult(estado switch
        {
            CircuitState.Closed => HealthCheckResult.Healthy("Circuito cerrado", datos),
            CircuitState.HalfOpen => HealthCheckResult.Degraded("Circuito semiabierto, probando recuperación", data: datos),
            _ => HealthCheckResult.Degraded("Circuito abierto, se responde con fallback", data: datos)
        });
    }
}
