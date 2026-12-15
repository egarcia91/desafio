using Banco.Application.Common;

namespace Banco.Application.Cuentas;

public sealed class CuentaService(ICuentaRepository cuentas)
{
    public const int TamanoMaximo = 200;

    public async Task<CuentaDetalleDto?> ObtenerAsync(int id, int pagina, int tamano, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamano, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamano, TamanoMaximo);

        var cuenta = await cuentas.ObtenerAsync(id, ct);
        if (cuenta is null)
            return null;

        var movimientos = await cuentas.ListarMovimientosAsync(id, pagina, tamano, ct);

        return new CuentaDetalleDto(
            cuenta.Id,
            cuenta.IdCliente,
            cuenta.Numero,
            cuenta.CodSucursal,
            cuenta.Saldo,
            new Pagina<MovimientoDto>(
                [.. movimientos.Items.Select(MovimientoDto.Desde)],
                movimientos.Numero,
                movimientos.Tamano,
                movimientos.Total));
    }
}
