using Banco.Application.Cuentas;
using Banco.Application.Situacion;

namespace Banco.Application.Clientes;

public sealed record ClienteDto(int Id, string Nombre, string Apellido, string Cuit);

public sealed record ClienteDetalleDto(
    int Id,
    string Nombre,
    string Apellido,
    string Cuit,
    IReadOnlyList<CuentaDto> Cuentas,
    SituacionBcraDto SituacionBcra);
