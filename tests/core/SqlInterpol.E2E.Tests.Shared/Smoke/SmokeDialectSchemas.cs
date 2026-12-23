namespace SqlInterpol.E2E.Tests.Shared.Smoke;

/// <summary>
/// Shared per-dialect DDL setup helpers used across Core ADO.NET, Dapper, and EF Core E2E smoke projects.
/// </summary>
public static class SmokeDialectSchemas
{
    public static class PostgreSql
    {
        public const string SmokeItemsTable = """
            CREATE TABLE "SmokeItems" (
                "Id" INT PRIMARY KEY,
                "Label" VARCHAR(100) NOT NULL,
                "Amount" NUMERIC(18, 2) NOT NULL,
                "Note" VARCHAR(100) NULL
            );
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE "SmokePayloads" (
                "Id" INT PRIMARY KEY,
                "Payload" BYTEA NOT NULL,
                "CorrelationId" UUID NOT NULL,
                "CreatedUtc" TIMESTAMPTZ NOT NULL,
                "EventDate" DATE NOT NULL,
                "EventTime" TIME NOT NULL,
                "RecordedAt" TIMESTAMPTZ NOT NULL
            );
            """;

        public static void SetupStoredProcedures(SqlFixtureBase fixture) => fixture.ExecuteSetupSql("""
            CREATE TABLE proc_log (order_id INT NOT NULL, status VARCHAR(50) NOT NULL);

            CREATE OR REPLACE PROCEDURE get_order_summary(
                IN p_id INT,
                OUT p_status VARCHAR(50),
                OUT p_total NUMERIC(18, 2))
            LANGUAGE plpgsql AS $$
            BEGIN
                p_status := 'Shipped';
                p_total := 149.95;
            END;
            $$;

            CREATE OR REPLACE PROCEDURE apply_discount(
                IN p_id INT,
                INOUT p_total NUMERIC(18, 2))
            LANGUAGE plpgsql AS $$
            BEGIN
                p_total := p_total - 15.00;
                INSERT INTO proc_log (order_id, status) VALUES (p_id, 'Discounted');
            END;
            $$;
            """);
    }

    public static class SqlServer
    {
        public const string SmokeItemsTable = """
            CREATE TABLE [SmokeItems] (
                [Id] INT PRIMARY KEY,
                [Label] NVARCHAR(100) NOT NULL,
                [Amount] DECIMAL(18, 2) NOT NULL,
                [Note] NVARCHAR(100) NULL
            );
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE [SmokePayloads] (
                [Id] INT PRIMARY KEY,
                [Payload] VARBINARY(64) NOT NULL,
                [CorrelationId] UNIQUEIDENTIFIER NOT NULL,
                [CreatedUtc] DATETIME2 NOT NULL,
                [EventDate] DATE NOT NULL,
                [EventTime] TIME NOT NULL,
                [RecordedAt] DATETIMEOFFSET NOT NULL
            );
            """;

        public static void SetupStoredProcedures(SqlFixtureBase fixture) => fixture.ExecuteSetupSql("""
            CREATE TABLE proc_log (order_id INT NOT NULL, status NVARCHAR(50) NOT NULL);
            GO
            CREATE PROCEDURE get_order_summary
                @p_id INT,
                @p_status NVARCHAR(50) OUTPUT,
                @p_total DECIMAL(18, 2) OUTPUT
            AS
            BEGIN
                SET @p_status = N'Shipped';
                SET @p_total = 149.95;
            END
            GO
            CREATE PROCEDURE apply_discount
                @p_id INT,
                @p_total DECIMAL(18, 2) OUTPUT
            AS
            BEGIN
                SET @p_total = @p_total - 15.00;
                INSERT INTO proc_log (order_id, status) VALUES (@p_id, N'Discounted');
            END
            """);
    }

    public static class MySql
    {
        public const string SmokeItemsTable = """
            CREATE TABLE `SmokeItems` (
                `Id` INT PRIMARY KEY,
                `Label` VARCHAR(100) NOT NULL,
                `Amount` DECIMAL(18, 2) NOT NULL,
                `Note` VARCHAR(100) NULL
            );
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE `SmokePayloads` (
                `Id` INT PRIMARY KEY,
                `Payload` VARBINARY(64) NOT NULL,
                `CorrelationId` CHAR(36) NOT NULL,
                `CreatedUtc` DATETIME(6) NOT NULL,
                `EventDate` DATE NOT NULL,
                `EventTime` TIME NOT NULL,
                `RecordedAt` DATETIME(6) NOT NULL
            );
            """;

        public static void SetupStoredProcedures(SqlFixtureBase fixture) => fixture.ExecuteSetupSql("""
            CREATE TABLE proc_log (order_id INT NOT NULL, status VARCHAR(50) NOT NULL);

            CREATE PROCEDURE get_order_summary(
                IN p_id INT,
                OUT p_status VARCHAR(50),
                OUT p_total DECIMAL(18, 2))
            BEGIN
                SET p_status = 'Shipped';
                SET p_total = 149.95;
            END;

            CREATE PROCEDURE apply_discount(
                IN p_id INT,
                INOUT p_total DECIMAL(18, 2))
            BEGIN
                SET p_total = p_total - 15.00;
                INSERT INTO proc_log (order_id, status) VALUES (p_id, 'Discounted');
            END;
            """);
    }

    public static class Oracle
    {
        public const string SmokeItemsTable = """
            CREATE TABLE "SmokeItems" (
                "Id" NUMBER(10) PRIMARY KEY,
                "Label" VARCHAR2(100) NOT NULL,
                "Amount" NUMBER(18, 2) NOT NULL,
                "Note" VARCHAR2(100) NULL
            )
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE "SmokePayloads" (
                "Id" NUMBER(10) PRIMARY KEY,
                "Payload" RAW(64) NOT NULL,
                "CorrelationId" RAW(16) NOT NULL,
                "CreatedUtc" TIMESTAMP NOT NULL,
                "EventDate" DATE NOT NULL,
                "EventTime" VARCHAR2(32) NOT NULL,
                "RecordedAt" TIMESTAMP WITH TIME ZONE NOT NULL
            )
            """;

        public static void SetupStoredProcedures(SqlFixtureBase fixture)
        {
            fixture.ExecuteSetupSql("""
                CREATE TABLE proc_log (order_id NUMBER(10) NOT NULL, status VARCHAR2(50) NOT NULL)
                """);

            fixture.ExecuteSetupSql("""
                CREATE OR REPLACE PROCEDURE get_order_summary(
                    p_id IN NUMBER,
                    p_status OUT VARCHAR2,
                    p_total OUT NUMBER)
                AS
                BEGIN
                    p_status := 'Shipped';
                    p_total := 149.95;
                END;
                """);

            fixture.ExecuteSetupSql("""
                CREATE OR REPLACE PROCEDURE apply_discount(
                    p_id IN NUMBER,
                    p_total IN OUT NUMBER)
                AS
                BEGIN
                    p_total := p_total - 15.00;
                    INSERT INTO proc_log (order_id, status) VALUES (p_id, 'Discounted');
                END;
                """);
        }
    }

    public static class SqLite
    {
        public const string SmokeItemsTable = """
            CREATE TABLE "SmokeItems" (
                "Id" INTEGER PRIMARY KEY,
                "Label" TEXT NOT NULL,
                "Amount" REAL NOT NULL,
                "Note" TEXT NULL
            );
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE "SmokePayloads" (
                "Id" INTEGER PRIMARY KEY,
                "Payload" BLOB NOT NULL,
                "CorrelationId" TEXT NOT NULL,
                "CreatedUtc" TEXT NOT NULL,
                "EventDate" TEXT NOT NULL,
                "EventTime" TEXT NOT NULL,
                "RecordedAt" TEXT NOT NULL
            );
            """;
    }

    public static class Firebird
    {
        public const string SmokeItemsTable = """
            CREATE TABLE "SmokeItems" (
                "Id" INT NOT NULL PRIMARY KEY,
                "Label" VARCHAR(100) NOT NULL,
                "Amount" DECIMAL(18, 2) NOT NULL,
                "Note" VARCHAR(100)
            );
            """;

        public const string BinaryTemporalTable = """
            CREATE TABLE "SmokePayloads" (
                "Id" INT NOT NULL PRIMARY KEY,
                "Payload" BLOB SUB_TYPE BINARY NOT NULL,
                "CorrelationId" CHAR(16) CHARACTER SET OCTETS NOT NULL,
                "CreatedUtc" TIMESTAMP NOT NULL,
                "EventDate" DATE NOT NULL,
                "EventTime" VARCHAR(32) NOT NULL,
                "RecordedAt" TIMESTAMP NOT NULL
            );
            """;

        public static void SetupStoredProcedures(SqlFixtureBase fixture) => fixture.ExecuteSetupSql("""
            SET TERM ^ ;
            CREATE PROCEDURE get_order_summary(p_id INT)
            RETURNS (p_status VARCHAR(50), p_total DECIMAL(18, 2)) AS
            BEGIN
                p_status = 'Shipped';
                p_total = 149.95;
            END^
            SET TERM ; ^
            """);
    }
}
