namespace Banco.Application.Common;

/// <summary>Identificador del request en curso, accesible desde cualquier capa.</summary>
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; set; }
}
