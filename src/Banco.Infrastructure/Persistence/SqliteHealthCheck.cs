using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Banco.Infrastructure.Persistence;

public sealed class SqliteHealthCheck(SqliteConnectionFactory conexiones) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await using var conexion = await conexiones.AbrirAsync(ct);
            await using var comando = conexion.CreateCommand();

            // Consulta una tabla real: un SELECT 1 daría bien aunque falte correr masterSQL.sql.
            comando.CommandText = "SELECT MAX(version) FROM schema_version";
            var version = await comando.ExecuteScalarAsync(ct);

            return HealthCheckResult.Healthy($"Esquema en versión {version}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("No se puede consultar la base de datos", ex);
        }
    }
}
