-- =============================================================================
-- masterSQL.sql - Traslado del mismo patrón a SQL Server (ilustrativo)
--
-- No lo usa la aplicación. Muestra cómo se expresa la idempotencia en el motor
-- productivo: chequeo de catálogo antes de cada CREATE / ALTER.
-- =============================================================================
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
    CREATE TABLE dbo.Clientes (
        id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
        nombre     VARCHAR(255)      NOT NULL,
        apellido   VARCHAR(255)      NOT NULL,
        cuit       VARCHAR(11)       NOT NULL,
        created_at DATETIME2(0)      NOT NULL CONSTRAINT DF_Clientes_created DEFAULT SYSUTCDATETIME(),
        updated_at DATETIME2(0)      NOT NULL CONSTRAINT DF_Clientes_updated DEFAULT SYSUTCDATETIME()
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UX_Clientes_cuit' AND object_id = OBJECT_ID(N'dbo.Clientes'))
    CREATE UNIQUE INDEX UX_Clientes_cuit ON dbo.Clientes (cuit);
GO

-- Ejemplo de evolución: agregar una columna solo si todavía no existe.
IF NOT EXISTS (SELECT 1 FROM sys.columns
               WHERE name = N'email' AND object_id = OBJECT_ID(N'dbo.Clientes'))
    ALTER TABLE dbo.Clientes ADD email VARCHAR(255) NULL;
GO

-- Ejemplo de evolución: ampliar una columna solo si todavía tiene el largo viejo.
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'Clientes'
             AND COLUMN_NAME = N'nombre' AND CHARACTER_MAXIMUM_LENGTH < 300)
    ALTER TABLE dbo.Clientes ALTER COLUMN nombre VARCHAR(300) NOT NULL;
GO
