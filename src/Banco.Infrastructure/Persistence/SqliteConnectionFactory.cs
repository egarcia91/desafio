using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace Banco.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory(IOptions<DatabaseOptions> options)
{
    /// <summary>
    /// Conexión de solo lectura: la API no modifica datos ni esquema, y si la base no existe
    /// falla en lugar de crear un archivo vacío.
    /// </summary>
    public Task<SqliteConnection> AbrirAsync(CancellationToken ct) => AbrirAsync(SqliteOpenMode.ReadOnly, ct);

    internal async Task<SqliteConnection> AbrirAsync(SqliteOpenMode modo, CancellationToken ct)
    {
        var builder = new SqliteConnectionStringBuilder(options.Value.ConnectionString)
        {
            Mode = modo,
            ForeignKeys = true
        };

        var conexion = new SqliteConnection(builder.ConnectionString);
        try
        {
            await conexion.OpenAsync(ct);
            return conexion;
        }
        catch
        {
            await conexion.DisposeAsync();
            throw;
        }
    }
}
