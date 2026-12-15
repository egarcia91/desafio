using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Banco.Tests.Soporte;

/// <summary>
/// Reemplaza la red: es el HttpMessageHandler que recibe lo que el HttpClient del BCRA enviaría.
/// Todo lo demás (resiliencia, headers, mapeo) es el código real.
/// </summary>
public sealed class BcraFalso : HttpMessageHandler
{
    public const string JsonOk = """
        {"status":200,"results":{"identificacion":30500010912,"denominacion":"EMPRESA DE PRUEBA","periodos":[
          {"periodo":"202610","entidades":[
            {"entidad":"BANCO A","situacion":1,"monto":1500.0,"diasAtrasoPago":0},
            {"entidad":"BANCO B","situacion":3,"monto":250.5,"diasAtrasoPago":95}]}]}}
        """;

    private int _llamadas;

    public int Llamadas => _llamadas;
    public ConcurrentQueue<string?> CorrelationIds { get; } = [];

    /// <summary>Respuesta según el número de llamada, empezando en 1.</summary>
    public Func<int, CancellationToken, Task<HttpResponseMessage>> Responder { get; set; } =
        (_, _) => Task.FromResult(Ok());

    public void ResponderSiempre(HttpStatusCode status) =>
        Responder = (_, _) => Task.FromResult(new HttpResponseMessage(status));

    public static HttpResponseMessage Ok(string json = JsonOk) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        CorrelationIds.Enqueue(request.Headers.TryGetValues("X-Correlation-ID", out var v) ? v.Single() : null);
        return Responder(Interlocked.Increment(ref _llamadas), ct);
    }

    // IHttpClientFactory recicla handlers; este vive lo que dure el test.
    protected override void Dispose(bool disposing) { }
}
