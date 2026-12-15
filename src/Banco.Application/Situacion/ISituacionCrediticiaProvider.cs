using Banco.Domain.Clientes;

namespace Banco.Application.Situacion;

/// <summary>
/// Situación crediticia con cache y fallback. Nunca lanza por una falla del BCRA:
/// la informa en <see cref="ConsultaSituacion.Estado"/>.
/// </summary>
public interface ISituacionCrediticiaProvider
{
    Task<ConsultaSituacion> ObtenerAsync(Cuit cuit, CancellationToken ct);
}
