using System.ComponentModel.DataAnnotations;

namespace Banco.Infrastructure.Caching;

public sealed class CacheOptions
{
    public const string Seccion = "CacheOptions";

    /// <summary>Cuánto tiempo se considera vigente una respuesta del BCRA.</summary>
    [Range(1, int.MaxValue)]
    public int BcraExpirationSeconds { get; init; }

    /// <summary>
    /// Tiempo extra que se conserva el dato ya vencido, para usarlo solo si el BCRA falla. Con 0 se desactiva.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int BcraStaleSeconds { get; init; } = 86_400;
}
