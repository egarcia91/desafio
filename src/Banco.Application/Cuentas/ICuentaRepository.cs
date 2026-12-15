using Banco.Application.Common;
using Banco.Domain.Cuentas;

namespace Banco.Application.Cuentas;

public interface ICuentaRepository
{
    Task<IReadOnlyList<Cuenta>> ListarPorClienteAsync(int idCliente, CancellationToken ct);
    Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct);

    /// <summary>Movimientos de la cuenta, del más reciente al más antiguo.</summary>
    Task<Pagina<Movimiento>> ListarMovimientosAsync(int idCuenta, int pagina, int tamano, CancellationToken ct);
}
