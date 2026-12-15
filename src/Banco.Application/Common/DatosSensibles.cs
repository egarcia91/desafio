using System.Text.RegularExpressions;

namespace Banco.Application.Common;

public static partial class DatosSensibles
{
    /// <summary>
    /// Enmascara los CUIT que aparezcan en un texto antes de loguearlo: 27000000022 pasa a 27******022.
    /// </summary>
    public static string EnmascararCuit(string texto) => CuitRegex().Replace(texto, "$1******$2");

    [GeneratedRegex(@"(?<!\d)(\d{2})-?\d{6}(\d{2}-?\d)(?!\d)")]
    private static partial Regex CuitRegex();
}
