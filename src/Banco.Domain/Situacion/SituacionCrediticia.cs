namespace Banco.Domain.Situacion;

/// <summary>Deuda informada por una entidad. El monto está en miles de pesos, como lo publica el BCRA.</summary>
public sealed record DeudaEntidad(string Entidad, int Situacion, decimal MontoEnMiles, int DiasAtraso);

/// <param name="Codigo">Período informado, con formato AAAAMM.</param>
public sealed record PeriodoDeuda(string Codigo, IReadOnlyList<DeudaEntidad> Deudas);

/// <summary>Lo que la Central de Deudores informa sobre una persona.</summary>
public sealed record SituacionCrediticia(string Denominacion, IReadOnlyList<PeriodoDeuda> Periodos)
{
    /// <summary>AAAAMM ordena cronológicamente como texto.</summary>
    public PeriodoDeuda? UltimoPeriodo => Periodos.MaxBy(p => p.Codigo, StringComparer.Ordinal);

    /// <summary>La clasificación más grave entre las entidades del último período.</summary>
    public int? PeorSituacion => UltimoPeriodo?.Deudas.Max(d => (int?)d.Situacion);

    public decimal DeudaTotalEnMiles => UltimoPeriodo?.Deudas.Sum(d => d.MontoEnMiles) ?? 0;
}
