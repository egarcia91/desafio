using Banco.Application.Common;

namespace Banco.Infrastructure.Observability;

/// <summary>AsyncLocal acompaña al flujo asincrónico de cada request sin depender de HttpContext.</summary>
public sealed class CorrelationIdAccessor : ICorrelationIdAccessor
{
    private readonly AsyncLocal<string?> _valor = new();

    public string? CorrelationId
    {
        get => _valor.Value;
        set => _valor.Value = value;
    }
}
