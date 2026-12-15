using Banco.Domain.Clientes;

namespace Banco.Application.Clientes;

public interface IClienteRepository
{
    Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken ct);
    Task<Cliente?> ObtenerPorCuitAsync(Cuit cuit, CancellationToken ct);
}
