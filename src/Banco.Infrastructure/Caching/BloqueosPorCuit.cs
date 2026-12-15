using Banco.Domain.Clientes;

namespace Banco.Infrastructure.Caching;

/// <summary>
/// Exclusión mutua por CUIT con una cantidad fija de semáforos, para que la memoria no crezca con
/// cada CUIT consultado. Dos CUIT distintos pueden compartir semáforo: se esperan, pero no se mezclan.
/// </summary>
public sealed class BloqueosPorCuit
{
    private readonly SemaphoreSlim[] _semaforos =
        [.. Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1))];

    public async Task<IDisposable> TomarAsync(Cuit cuit, CancellationToken ct)
    {
        var semaforo = _semaforos[(uint)cuit.Valor.GetHashCode() % _semaforos.Length];
        await semaforo.WaitAsync(ct);
        return new Liberador(semaforo);
    }

    private sealed class Liberador(SemaphoreSlim semaforo) : IDisposable
    {
        public void Dispose() => semaforo.Release();
    }
}
