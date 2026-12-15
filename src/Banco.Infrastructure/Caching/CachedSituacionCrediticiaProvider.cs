using Banco.Application.Common;
using Banco.Application.Situacion;
using Banco.Domain.Clientes;
using Banco.Domain.Situacion;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Banco.Infrastructure.Caching;

/// <summary>
/// Cache por CUIT delante del BCRA. La entrada vive más que su vigencia: vencida ya no se sirve
/// normalmente, pero queda como respaldo por si el BCRA falla.
/// </summary>
public sealed class CachedSituacionCrediticiaProvider(
    IBcraClient bcra,
    IMemoryCache cache,
    BloqueosPorCuit bloqueos,
    IOptions<CacheOptions> options,
    TimeProvider reloj,
    ILogger<CachedSituacionCrediticiaProvider> logger) : ISituacionCrediticiaProvider
{
    private readonly TimeSpan _vigencia = TimeSpan.FromSeconds(options.Value.BcraExpirationSeconds);
    private readonly TimeSpan _respaldo = TimeSpan.FromSeconds(options.Value.BcraStaleSeconds);

    public async Task<ConsultaSituacion> ObtenerAsync(Cuit cuit, CancellationToken ct)
    {
        var cuitLog = DatosSensibles.EnmascararCuit(cuit.Valor);

        if (BuscarVigente(cuit) is { } vigente)
        {
            logger.LogInformation("Cache HIT {Cuit}", cuitLog);
            return AConsulta(vigente);
        }

        // Si llegan varios requests del mismo CUIT a la vez, solo el primero llama al BCRA.
        using var _ = await bloqueos.TomarAsync(cuit, ct);

        if (BuscarVigente(cuit) is { } recienCargado)
        {
            logger.LogInformation("Cache HIT {Cuit} (cargado por otro request)", cuitLog);
            return AConsulta(recienCargado);
        }

        logger.LogInformation("Cache MISS {Cuit}", cuitLog);

        try
        {
            var entrada = new Entrada(await bcra.ConsultarDeudasAsync(cuit, ct), reloj.GetUtcNow());
            cache.Set(Clave(cuit), entrada, _vigencia + _respaldo);
            return AConsulta(entrada);
        }
        catch (BcraNoDisponibleException ex)
        {
            if (cache.TryGetValue(Clave(cuit), out Entrada? vencida) && vencida is not null)
            {
                logger.LogWarning("Fallback {Cuit}: dato vencido del {Fecha:u}. {Motivo}",
                    cuitLog, vencida.ObtenidoEn, ex.Message);
                return new ConsultaSituacion(EstadoConsulta.Desactualizado, vencida.Situacion, vencida.ObtenidoEn);
            }

            logger.LogWarning("Fallback {Cuit}: sin dato previo, respuesta parcial. {Motivo}", cuitLog, ex.Message);
            return new ConsultaSituacion(EstadoConsulta.NoDisponible, null, null);
        }
    }

    private Entrada? BuscarVigente(Cuit cuit) =>
        cache.TryGetValue(Clave(cuit), out Entrada? entrada)
        && entrada is not null
        && reloj.GetUtcNow() - entrada.ObtenidoEn < _vigencia
            ? entrada
            : null;

    // "Sin datos" también se cachea: es una respuesta válida y evita repetir la consulta.
    private static ConsultaSituacion AConsulta(Entrada entrada) => new(
        entrada.Situacion is null ? EstadoConsulta.SinDatos : EstadoConsulta.Disponible,
        entrada.Situacion,
        entrada.ObtenidoEn);

    private static string Clave(Cuit cuit) => $"bcra:{cuit.Valor}";

    private sealed record Entrada(SituacionCrediticia? Situacion, DateTimeOffset ObtenidoEn);
}
