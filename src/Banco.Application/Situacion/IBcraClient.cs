using Banco.Domain.Clientes;
using Banco.Domain.Situacion;

namespace Banco.Application.Situacion;

public interface IBcraClient
{
    /// <returns>La situación informada, o null si el BCRA no tiene datos para ese CUIT.</returns>
    /// <exception cref="BcraNoDisponibleException">El BCRA no respondió o respondió con error.</exception>
    Task<SituacionCrediticia?> ConsultarDeudasAsync(Cuit cuit, CancellationToken ct);
}

public sealed class BcraNoDisponibleException(string motivo, Exception? inner = null) : Exception(motivo, inner);
