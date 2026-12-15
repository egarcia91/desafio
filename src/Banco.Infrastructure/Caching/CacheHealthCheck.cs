using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Banco.Infrastructure.Caching;

public sealed class CacheHealthCheck(IMemoryCache cache) : IHealthCheck
{
    private const string Clave = "health";

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        cache.Set(Clave, true, TimeSpan.FromSeconds(5));

        return Task.FromResult(cache.TryGetValue(Clave, out _)
            ? HealthCheckResult.Healthy("Lectura y escritura correctas")
            : HealthCheckResult.Degraded("El cache no conserva los datos"));
    }
}
