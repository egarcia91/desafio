using System.Diagnostics;
using Banco.Application.Common;
using Microsoft.Extensions.Logging;

namespace Banco.Infrastructure.Bcra;

/// <summary>
/// Loguea cada intento real contra el BCRA. Es el handler más interno, por eso los reintentos
/// aparecen como líneas separadas y con el circuito abierto no se loguea nada.
/// </summary>
public sealed class BcraLoggingHandler(ILogger<BcraLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var url = DatosSensibles.EnmascararCuit(request.RequestUri!.ToString());
        var inicio = Stopwatch.GetTimestamp();
        logger.LogInformation("BCRA request {Metodo} {Url}", request.Method, url);

        try
        {
            var respuesta = await base.SendAsync(request, ct);

            // Lee el cuerpo acá para que el timeout por intento también cubra la descarga.
            await respuesta.Content.LoadIntoBufferAsync(ct);

            logger.LogInformation("BCRA response {Status} en {Ms:0} ms, {Bytes} bytes",
                (int)respuesta.StatusCode, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,
                respuesta.Content.Headers.ContentLength);

            return respuesta;
        }
        catch (Exception ex)
        {
            logger.LogWarning("BCRA sin respuesta tras {Ms:0} ms: {Error}",
                Stopwatch.GetElapsedTime(inicio).TotalMilliseconds, ex.Message);
            throw;
        }
    }
}
