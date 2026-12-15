using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace Banco.Infrastructure.Persistence;

/// <summary>
/// Ejecuta los scripts SQL versionados, para no depender del cliente sqlite3. Solo se usa con
/// el comando explícito --init-db: la API nunca toca el esquema al arrancar.
/// </summary>
public sealed class DatabaseInitializer(SqliteConnectionFactory conexiones, ILogger<DatabaseInitializer> logger)
{
    private static readonly string[] Scripts = ["masterSQL.sql", "seed.sql"];

    public async Task EjecutarAsync(string carpetaScripts, CancellationToken ct = default)
    {
        await using var conexion = await conexiones.AbrirAsync(SqliteOpenMode.ReadWriteCreate, ct);

        foreach (var script in Scripts)
        {
            await using var comando = conexion.CreateCommand();
            comando.CommandText = await File.ReadAllTextAsync(Path.Combine(carpetaScripts, script), ct);
            await comando.ExecuteNonQueryAsync(ct);
            logger.LogInformation("Script {Script} ejecutado sobre {Base}", script, conexion.DataSource);
        }
    }
}
