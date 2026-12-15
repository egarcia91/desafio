using Banco.Domain.Situacion;

namespace Banco.Infrastructure.Bcra;

// Contrato JSON del BCRA. No sale de esta capa: si la API externa cambia, cambia solo este mapeo.

internal sealed record BcraRespuesta(BcraResultado? Results);

internal sealed record BcraResultado(string? Denominacion, List<BcraPeriodo>? Periodos)
{
    public SituacionCrediticia ADominio() => new(
        Denominacion ?? "",
        [.. (Periodos ?? []).Select(p => new PeriodoDeuda(
            p.Periodo ?? "",
            [.. (p.Entidades ?? []).Select(e => new DeudaEntidad(
                e.Entidad ?? "", e.Situacion ?? 0, e.Monto ?? 0, e.DiasAtrasoPago ?? 0))]))]);
}

internal sealed record BcraPeriodo(string? Periodo, List<BcraEntidad>? Entidades);

internal sealed record BcraEntidad(string? Entidad, int? Situacion, decimal? Monto, int? DiasAtrasoPago);
