using System.Data;
using System.Globalization;
using Dapper;

namespace Banco.Infrastructure.Persistence;

/// <summary>
/// SQLite tipa por valor y no por columna: en una misma columna DECIMAL, 100.00 vuelve como long y
/// 100.50 como double, y las fechas vuelven como texto. Dapper asume el tipo de la primera fila, así
/// que sin estos handlers podría fallar al leer columnas mixtas.
/// </summary>
internal static class DapperTypeHandlers
{
    public static void Registrar()
    {
        SqlMapper.RemoveTypeMap(typeof(decimal));
        SqlMapper.AddTypeHandler(new DecimalHandler());
        SqlMapper.RemoveTypeMap(typeof(DateTime));
        SqlMapper.AddTypeHandler(new DateTimeHandler());
    }

    private sealed class DecimalHandler : SqlMapper.TypeHandler<decimal>
    {
        public override decimal Parse(object value) => Convert.ToDecimal(value, CultureInfo.InvariantCulture);

        public override void SetValue(IDbDataParameter parameter, decimal value) => parameter.Value = value;
    }

    private sealed class DateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        public override DateTime Parse(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture);

        public override void SetValue(IDbDataParameter parameter, DateTime value) => parameter.Value = value;
    }
}
