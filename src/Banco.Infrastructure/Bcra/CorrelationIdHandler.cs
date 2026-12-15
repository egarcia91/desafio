using Banco.Application.Common;

namespace Banco.Infrastructure.Bcra;

/// <summary>Propaga el Correlation ID del request en curso a la llamada saliente.</summary>
public sealed class CorrelationIdHandler(ICorrelationIdAccessor correlacion) : DelegatingHandler
{
    public const string Header = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (correlacion.CorrelationId is { } id)
            request.Headers.TryAddWithoutValidation(Header, id);

        return base.SendAsync(request, ct);
    }
}
