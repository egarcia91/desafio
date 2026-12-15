using Banco.Application.Common;
using Banco.Application.Cuentas;
using Banco.Domain.Cuentas;

namespace Banco.Infrastructure.Persistence;

public sealed class CuentaRepository(SqlExecutor sql) : ICuentaRepository
{
    public async Task<IReadOnlyList<Cuenta>> ListarPorClienteAsync(int idCliente, CancellationToken ct)
    {
        var filas = await sql.QueryAsync<FilaCuenta>(
            """
            SELECT id, idCliente, numero, codSucursal, saldo
            FROM Cuentas
            WHERE idCliente = @idCliente
            ORDER BY codSucursal, numero
            """,
            new { idCliente }, ct);

        return [.. filas.Select(f => f.ADominio())];
    }

    public async Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct)
    {
        var filas = await sql.QueryAsync<FilaCuenta>(
            "SELECT id, idCliente, numero, codSucursal, saldo FROM Cuentas WHERE id = @id", new { id }, ct);

        return filas.SingleOrDefault()?.ADominio();
    }

    public async Task<Pagina<Movimiento>> ListarMovimientosAsync(
        int idCuenta, int pagina, int tamano, CancellationToken ct)
    {
        var total = await sql.QueryAsync<int>(
            "SELECT COUNT(*) FROM Movimientos WHERE idCuenta = @idCuenta", new { idCuenta }, ct);

        var filas = await sql.QueryAsync<FilaMovimiento>(
            """
            SELECT id, idCuenta, fecha, tipo, descripcion, importe
            FROM Movimientos
            WHERE idCuenta = @idCuenta
            ORDER BY fecha DESC, id DESC
            LIMIT @tamano OFFSET @salto
            """,
            new { idCuenta, tamano, salto = (pagina - 1L) * tamano }, ct);

        return new Pagina<Movimiento>([.. filas.Select(f => f.ADominio())], pagina, tamano, total[0]);
    }

    private sealed class FilaCuenta
    {
        public int Id { get; init; }
        public int IdCliente { get; init; }
        public string Numero { get; init; } = "";
        public string CodSucursal { get; init; } = "";
        public decimal Saldo { get; init; }

        public Cuenta ADominio() => new(Id, IdCliente, Numero, CodSucursal, Saldo);
    }

    private sealed class FilaMovimiento
    {
        public int Id { get; init; }
        public int IdCuenta { get; init; }
        public DateTime Fecha { get; init; }
        public string Tipo { get; init; } = "";
        public string Descripcion { get; init; } = "";
        public decimal Importe { get; init; }

        public Movimiento ADominio() => new(Id, IdCuenta, Fecha, Tipo, Descripcion, Importe);
    }
}
