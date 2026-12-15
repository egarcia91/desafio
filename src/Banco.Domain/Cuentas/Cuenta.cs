namespace Banco.Domain.Cuentas;

public sealed record Cuenta(int Id, int IdCliente, string Numero, string CodSucursal, decimal Saldo);
