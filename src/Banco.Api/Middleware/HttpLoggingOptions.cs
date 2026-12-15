namespace Banco.Api.Middleware;

public sealed class HttpLoggingOptions
{
    public const string Seccion = "HttpLoggingOptions";

    /// <summary>
    /// Incluye el cuerpo de la respuesta en el log. Apagado por defecto porque contiene datos
    /// personales y saldos: conviene solo en desarrollo.
    /// </summary>
    public bool LogResponseBody { get; init; }
}
