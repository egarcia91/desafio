using System.Diagnostics.CodeAnalysis;

namespace Banco.Domain.Clientes;

/// <summary>CUIT/CUIL válido: 11 dígitos con dígito verificador correcto (módulo 11).</summary>
public sealed record Cuit
{
    private static readonly int[] Pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    private Cuit(string valor) => Valor = valor;

    /// <summary>Los 11 dígitos, sin guiones.</summary>
    public string Valor { get; }

    /// <summary>Acepta el CUIT con o sin guiones (30-50001091-2 o 30500010912).</summary>
    public static bool TryParse(string? texto, [NotNullWhen(true)] out Cuit? cuit)
    {
        cuit = null;
        var digitos = texto?.Trim().Replace("-", "");

        if (digitos is not { Length: 11 } || !digitos.All(char.IsAsciiDigit))
            return false;

        if (CalcularVerificador(digitos) != digitos[10] - '0')
            return false;

        cuit = new Cuit(digitos);
        return true;
    }

    public override string ToString() => Valor;

    private static int CalcularVerificador(string digitos)
    {
        var suma = Pesos.Select((peso, i) => peso * (digitos[i] - '0')).Sum();

        // Un resultado de 10 no corresponde a ningún dígito, así que ese CUIT nunca es válido.
        return (11 - suma % 11) % 11;
    }
}
