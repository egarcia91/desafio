namespace Banco.Domain.Situacion;

/// <summary>Clasificación de deudores del BCRA.</summary>
public static class ClasificacionDeudor
{
    public static string Describir(int situacion) => situacion switch
    {
        1 => "Normal",
        2 => "Riesgo bajo / con seguimiento especial",
        3 => "Riesgo medio / con problemas",
        4 => "Riesgo alto / alto riesgo de insolvencia",
        5 => "Irrecuperable",
        6 => "Irrecuperable por disposición técnica",
        _ => "Sin clasificar"
    };
}
