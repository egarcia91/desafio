using Banco.Application.Common;
using Banco.Domain.Cuentas;

namespace Banco.Application.Cuentas;

public sealed record CuentaDto(int Id, string Numero, string CodSucursal, decimal Saldo)
{
    public static CuentaDto Desde(Cuenta c) => new(c.Id, c.Numero, c.CodSucursal, c.Saldo);
}

public sealed record MovimientoDto(
    int Id, DateTime Fecha, string Tipo, string Descripcion, decimal Importe, Naturaleza Naturaleza)
{
    public static MovimientoDto Desde(Movimiento m) =>
        new(m.Id, m.Fecha, m.Tipo, m.Descripcion, m.Importe, m.Naturaleza);
}

public sealed record CuentaDetalleDto(
    int Id,
    int IdCliente,
    string Numero,
    string CodSucursal,
    decimal Saldo,
    Pagina<MovimientoDto> Movimientos);
