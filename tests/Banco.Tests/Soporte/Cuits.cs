using Banco.Domain.Clientes;

namespace Banco.Tests.Soporte;

public static class Cuits
{
    public static readonly Cuit Ana = Crear("27000000022");
    public static readonly Cuit Bruno = Crear("20000000036");

    private static Cuit Crear(string texto) =>
        Cuit.TryParse(texto, out var cuit) ? cuit : throw new ArgumentException(texto);
}
