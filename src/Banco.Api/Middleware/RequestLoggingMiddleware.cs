using System.Diagnostics;
using System.Text;
using Banco.Application.Common;
using Microsoft.Extensions.Options;

namespace Banco.Api.Middleware;

/// <summary>Loguea el request y la response de cada endpoint, con los CUIT enmascarados.</summary>
public sealed class RequestLoggingMiddleware(
    RequestDelegate next, IOptions<HttpLoggingOptions> options, ILogger<RequestLoggingMiddleware> logger)
{
    private const int MaximoCuerpo = 4096;

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var url = DatosSensibles.EnmascararCuit($"{request.Path}{request.QueryString}");
        var inicio = Stopwatch.GetTimestamp();

        logger.LogInformation("Request {Metodo} {Url}", request.Method, url);

        if (!options.Value.LogResponseBody)
        {
            await next(context);
            LoguearRespuesta(context, url, inicio);
            return;
        }

        var original = context.Response.Body;
        using var copia = new MemoryStream();
        context.Response.Body = copia;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        LoguearRespuesta(context, url, inicio);

        var bytes = copia.GetBuffer().AsMemory(0, (int)copia.Length);
        // Primero enmascara y después recorta, para no dejar un CUIT cortado sin enmascarar.
        var cuerpo = DatosSensibles.EnmascararCuit(Encoding.UTF8.GetString(bytes.Span));
        logger.LogInformation("Response body {Cuerpo}",
            cuerpo.Length > MaximoCuerpo ? $"{cuerpo[..MaximoCuerpo]}..." : cuerpo);

        await original.WriteAsync(bytes, context.RequestAborted);
    }

    private void LoguearRespuesta(HttpContext context, string url, long inicio) =>
        logger.LogInformation("Response {Status} {Metodo} {Url} en {Ms:0.0} ms",
            context.Response.StatusCode, context.Request.Method, url,
            Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
}
