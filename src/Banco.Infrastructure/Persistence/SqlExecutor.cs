using System.Diagnostics;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Extensions.Logging;

namespace Banco.Infrastructure.Persistence;

/// <summary>
/// Punto único de acceso a Dapper, que no loguea por sí mismo. Registra cada query con su duración.
/// Los valores de los parámetros no se loguean porque pueden contener datos personales.
/// </summary>
public sealed partial class SqlExecutor(SqliteConnectionFactory conexiones, ILogger<SqlExecutor> logger)
{
    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? parametros, CancellationToken ct)
    {
        var inicio = Stopwatch.GetTimestamp();
        await using var conexion = await conexiones.AbrirAsync(ct);

        var filas = (await conexion.QueryAsync<T>(
            new CommandDefinition(sql, parametros, cancellationToken: ct))).AsList();

        logger.LogInformation("SQL {Sql} -> {Filas} filas en {Ms:0.0} ms",
            Espacios().Replace(sql, " ").Trim(), filas.Count, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);

        return filas;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();
}
