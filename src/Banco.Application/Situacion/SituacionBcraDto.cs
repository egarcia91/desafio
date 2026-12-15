using Banco.Domain.Situacion;

namespace Banco.Application.Situacion;

public sealed record DeudaDto(
    string Entidad, int Situacion, string Descripcion, decimal MontoEnMiles, int DiasAtraso);

/// <param name="ConsultadoEn">Cuándo se obtuvo el dato del BCRA. Permite saber qué tan viejo es.</param>
/// <param name="Deudas">Deudas del último período informado.</param>
public sealed record SituacionBcraDto(
    EstadoConsulta Estado,
    DateTimeOffset? ConsultadoEn,
    string? Denominacion,
    string? Periodo,
    int? PeorSituacion,
    string? Descripcion,
    decimal? DeudaTotalEnMiles,
    IReadOnlyList<DeudaDto> Deudas)
{
    public static SituacionBcraDto Desde(ConsultaSituacion consulta)
    {
        var s = consulta.Situacion;
        var peor = s?.PeorSituacion;

        return new SituacionBcraDto(
            consulta.Estado,
            consulta.ConsultadoEn,
            s?.Denominacion,
            s?.UltimoPeriodo?.Codigo,
            peor,
            peor is null ? null : ClasificacionDeudor.Describir(peor.Value),
            s?.DeudaTotalEnMiles,
            [.. (s?.UltimoPeriodo?.Deudas ?? []).Select(d => new DeudaDto(
                d.Entidad, d.Situacion, ClasificacionDeudor.Describir(d.Situacion), d.MontoEnMiles, d.DiasAtraso))]);
    }
}
