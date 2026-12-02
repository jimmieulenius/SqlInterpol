CREATE TABLE [dbo].[Products] (
    [Id] INT IDENTITY(1, 1) PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL DEFAULT 0,
    [CategoryId] INT NOT NULL DEFAULT 0,
    [Price] DECIMAL(10, 2) NOT NULL DEFAULT 0
);

CREATE TABLE [dbo].[Orders] (
    [Id] INT IDENTITY(1, 1) PRIMARY KEY,
    [CustomerId] INT NOT NULL DEFAULT 0,
    [order_status] NVARCHAR(50) NOT NULL,
    [Total] DECIMAL(10, 2) NOT NULL,
    [CategoryId] INT NOT NULL DEFAULT 0,
    [created_at] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE [dbo].[tbl_complex_products] (
    [Id] INT PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [Status] INT NOT NULL,
    [Category] NVARCHAR(50) NOT NULL
);
