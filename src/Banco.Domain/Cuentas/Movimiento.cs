namespace Banco.Domain.Cuentas;

public enum Naturaleza
{
    Credito,
    Debito
}

/// <summary>Movimiento de una cuenta. El importe lleva signo: positivo acredita, negativo debita.</summary>
public sealed record Movimiento(
    int Id, int IdCuenta, DateTime Fecha, string Tipo, string Descripcion, decimal Importe)
{
    public Naturaleza Naturaleza => Importe < 0 ? Naturaleza.Debito : Naturaleza.Credito;
}
