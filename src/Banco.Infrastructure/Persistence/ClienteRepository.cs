using Banco.Application.Clientes;
using Banco.Domain.Clientes;

namespace Banco.Infrastructure.Persistence;

public sealed class ClienteRepository(SqlExecutor sql) : IClienteRepository
{
    public async Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken ct)
    {
        var filas = await sql.QueryAsync<Fila>(
            "SELECT id, nombre, apellido, cuit FROM Clientes ORDER BY apellido, nombre, id", null, ct);

        return [.. filas.Select(f => f.ADominio())];
    }

    public async Task<Cliente?> ObtenerPorCuitAsync(Cuit cuit, CancellationToken ct)
    {
        var filas = await sql.QueryAsync<Fila>(
            "SELECT id, nombre, apellido, cuit FROM Clientes WHERE cuit = @Cuit", new { Cuit = cuit.Valor }, ct);

        return filas.SingleOrDefault()?.ADominio();
    }

    // Dapper no puede usar el constructor de los records del dominio: SQLite devuelve long donde esperan int.
    private sealed class Fila
    {
        public int Id { get; init; }
        public string Nombre { get; init; } = "";
        public string Apellido { get; init; } = "";
        public string Cuit { get; init; } = "";

        public Cliente ADominio() => new(Id, Nombre, Apellido, Cuit);
    }
}
