using Banco.Domain.Situacion;

namespace Banco.Application.Situacion;

public enum EstadoConsulta
{
    /// <summary>Dato vigente, recién consultado o desde el cache.</summary>
    Disponible,

    /// <summary>El BCRA respondió que no tiene deudas registradas para ese CUIT.</summary>
    SinDatos,

    /// <summary>Fallback: el BCRA falló y se devuelve el último dato conocido, ya vencido.</summary>
    Desactualizado,

    /// <summary>Fallback: el BCRA falló y no hay ningún dato previo.</summary>
    NoDisponible
}

public sealed record ConsultaSituacion(
    EstadoConsulta Estado, SituacionCrediticia? Situacion, DateTimeOffset? ConsultadoEn);
