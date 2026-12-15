-- =============================================================================
-- seed.sql - Datos de prueba (SQLite). Ejecutar después de masterSQL.sql.
--
-- Idempotente: los ids son fijos e INSERT OR IGNORE saltea lo que ya existe.
-- Los clientes 2 a 4 son ficticios, con CUIT de dígito verificador válido. El
-- cliente 1 usa el CUIT público del Banco Nación para obtener datos reales del BCRA.
-- El saldo de cada cuenta coincide con la suma de sus movimientos.
-- =============================================================================

PRAGMA foreign_keys = ON;

BEGIN TRANSACTION;

INSERT OR IGNORE INTO Clientes (id, nombre, apellido, cuit) VALUES
    (1, 'Banco de la Nación', 'Argentina', '30500010912'),
    (2, 'Ana', 'Prueba', '27000000022'),
    (3, 'Bruno', 'Ejemplo', '20000000036'),
    (4, 'Carla', 'Ficticia', '27000000049');

INSERT OR IGNORE INTO Cuentas (id, idCliente, numero, codSucursal, saldo) VALUES
    (1, 1, '000100000001', '0001', 2179499.25),
    (2, 2, '000200000001', '0085', 931719.45),
    (3, 2, '000200000002', '0085', 562438.33),
    (4, 3, '000300000001', '0012', 74000.01);

INSERT OR IGNORE INTO Movimientos (id, idCuenta, fecha, tipo, descripcion, importe) VALUES
    (1, 1, '2026-11-02 10:15:00', 'TRANSFERENCIA RECIBIDA', 'Transferencia de terceros', 2500000.00),
    (2, 1, '2026-11-10 09:00:00', 'PAGO DE SERVICIOS (DEBITO AUTOMÁTICO)', 'Servicio eléctrico', -320500.75),
    (3, 2, '2026-11-03 08:00:00', 'HABERES / SUELDO ACREDITADO', 'Sueldo octubre', 1850000.00),
    (4, 2, '2026-11-05 19:42:10', 'COMPRA TARJETA DE DÉBITO', 'Supermercado', -87450.50),
    (5, 2, '2026-11-07 12:05:00', 'EXTRACCIÓN EN EFECTIVO (CAJERO)', 'Cajero sucursal 0085', -100000.00),
    (6, 2, '2026-11-08 03:00:00', 'REINTEGRO TARJETA DE DÉBITO', 'Promo supermercado', 17490.10),
    (7, 2, '2026-11-12 16:30:00', 'TRANSFERENCIA EMITIDA', 'Alquiler', -650000.00),
    (8, 2, '2026-11-20 11:11:00', 'PAGO DE PRÉSTAMO (CUOTA)', 'Cuota 3 de 24', -98320.15),
    (9, 3, '2026-11-15 10:00:00', 'DEPÓSITO EN EFECTIVO', 'Depósito por ventanilla', 50000.00),
    (10, 3, '2026-11-28 02:00:00', 'ACREDITACIÓN DE PLAZO FIJO', 'Plazo fijo 30 días', 512438.33),
    (11, 4, '2026-11-04 09:30:00', 'DEPÓSITO POR CAJERO AUTOMÁTICO', 'Depósito en efectivo', 120000.00),
    (12, 4, '2026-11-18 14:20:00', 'TRANSFERENCIA INMEDIATA SALIENTE (CI)', 'Pago a proveedor', -45999.99);

COMMIT;
