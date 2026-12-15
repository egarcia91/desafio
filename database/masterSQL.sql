-- =============================================================================
-- masterSQL.sql - Esquema del desafío (SQLite)
--
-- Única fuente de verdad del esquema. Es idempotente: se puede ejecutar N veces
-- sobre una base vacía o existente sin errores ni objetos duplicados.
--
-- Orden de ejecución: 1) masterSQL.sql   2) seed.sql (opcional, datos de prueba)
-- =============================================================================

PRAGMA foreign_keys = ON;

BEGIN TRANSACTION;

-- Registro de versiones aplicadas, para que un DBA pueda auditar la base.
CREATE TABLE IF NOT EXISTS schema_version (
    version     INTEGER      NOT NULL PRIMARY KEY,
    descripcion VARCHAR(255) NOT NULL,
    applied_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- -----------------------------------------------------------------------------
-- v1 - Estructura inicial
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Clientes (
    id         INTEGER      NOT NULL PRIMARY KEY,
    nombre     VARCHAR(255) NOT NULL,
    apellido   VARCHAR(255) NOT NULL,
    cuit       VARCHAR(11)  NOT NULL CHECK (length(cuit) = 11),
    created_at DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS Cuentas (
    id          INTEGER       NOT NULL PRIMARY KEY,
    idCliente   INTEGER       NOT NULL,
    numero      VARCHAR(12)   NOT NULL,
    codSucursal VARCHAR(4)    NOT NULL,
    saldo       DECIMAL(18,2) NOT NULL DEFAULT 0,
    created_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Cuentas_Clientes FOREIGN KEY (idCliente) REFERENCES Clientes (id)
);

-- importe lleva signo: positivo = crédito, negativo = débito.
CREATE TABLE IF NOT EXISTS Movimientos (
    id          INTEGER       NOT NULL PRIMARY KEY,
    idCuenta    INTEGER       NOT NULL,
    fecha       DATETIME      NOT NULL,
    tipo        VARCHAR(50)   NOT NULL,
    descripcion VARCHAR(50)   NOT NULL,
    importe     DECIMAL(18,2) NOT NULL CHECK (importe <> 0),
    created_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Movimientos_Cuentas FOREIGN KEY (idCuenta) REFERENCES Cuentas (id)
);

CREATE UNIQUE INDEX IF NOT EXISTS UX_Clientes_cuit ON Clientes (cuit);
CREATE UNIQUE INDEX IF NOT EXISTS UX_Cuentas_sucursal_numero ON Cuentas (codSucursal, numero);
CREATE INDEX IF NOT EXISTS IX_Cuentas_idCliente ON Cuentas (idCliente);
CREATE INDEX IF NOT EXISTS IX_Movimientos_idCuenta_fecha ON Movimientos (idCuenta, fecha DESC, id DESC);

INSERT OR IGNORE INTO schema_version (version, descripcion) VALUES (1, 'Estructura inicial');

-- -----------------------------------------------------------------------------
-- Próximos cambios: se agregan al final como un bloque nuevo (v2, v3, ...).
-- SQLite no tiene ALTER TABLE ... ADD COLUMN IF NOT EXISTS. El equivalente para
-- SQL Server, con ALTERs condicionales, está en database/sqlserver/masterSQL.sql.
-- -----------------------------------------------------------------------------

COMMIT;
