using Banco.Application.Cuentas;
using Banco.Application.Situacion;
using Banco.Domain.Clientes;

namespace Banco.Application.Clientes;

public sealed class ClienteService(
    IClienteRepository clientes,
    ICuentaRepository cuentas,
    ISituacionCrediticiaProvider situaciones)
{
    public async Task<IReadOnlyList<ClienteDto>> ListarAsync(CancellationToken ct)
    {
        var resultado = await clientes.ListarAsync(ct);
        return [.. resultado.Select(c => new ClienteDto(c.Id, c.Nombre, c.Apellido, c.Cuit))];
    }

    /// <summary>
    /// Devuelve null si no es cliente del banco. En ese caso no se consulta al BCRA.
    /// </summary>
    public async Task<ClienteDetalleDto?> ObtenerAsync(Cuit cuit, CancellationToken ct)
    {
        var cliente = await clientes.ObtenerPorCuitAsync(cuit, ct);
        if (cliente is null)
            return null;

        var susCuentas = await cuentas.ListarPorClienteAsync(cliente.Id, ct);
        var situacion = await situaciones.ObtenerAsync(cuit, ct);

        return new ClienteDetalleDto(
            cliente.Id,
            cliente.Nombre,
            cliente.Apellido,
            cliente.Cuit,
            [.. susCuentas.Select(CuentaDto.Desde)],
            SituacionBcraDto.Desde(situacion));
    }
}
