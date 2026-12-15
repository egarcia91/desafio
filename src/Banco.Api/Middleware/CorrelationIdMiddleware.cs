using Banco.Application.Common;
using Serilog.Context;

namespace Banco.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next, ICorrelationIdAccessor correlacion)
{
    public const string Header = "X-Correlation-ID";
    private const int LargoMaximo = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var recibido = context.Request.Headers[Header].ToString();
        var id = EsValido(recibido) ? recibido : Guid.NewGuid().ToString();

        correlacion.CorrelationId = id;
        context.TraceIdentifier = id;

        // OnStarting y no antes: si hay una excepción, el handler de errores limpia los headers.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[Header] = id;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", id))
            await next(context);
    }

    // El valor llega de afuera y termina en los logs y en otro header: se limita su largo y sus
    // caracteres para que no se puedan falsificar líneas de log.
    private static bool EsValido(string id) =>
        id.Length is > 0 and <= LargoMaximo && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
