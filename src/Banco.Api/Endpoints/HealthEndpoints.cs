using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Banco.Api.Endpoints;

public static class HealthEndpoints
{
    /// <summary>Healthy y Degraded responden 200 (la API atiende). Unhealthy responde 503.</summary>
    public static void MapHealth(this IEndpointRouteBuilder app) =>
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = (context, reporte) => context.Response.WriteAsJsonAsync(new
            {
                Estado = reporte.Status.ToString(),
                Servicios = reporte.Entries.ToDictionary(e => e.Key, e => new
                {
                    Estado = e.Value.Status.ToString(),
                    Detalle = e.Value.Description,
                    Datos = e.Value.Data.Count > 0 ? e.Value.Data : null
                })
            })
        });
}
