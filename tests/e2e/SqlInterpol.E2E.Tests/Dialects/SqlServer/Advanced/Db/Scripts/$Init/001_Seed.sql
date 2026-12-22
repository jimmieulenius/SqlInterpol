CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL,
    Status NVARCHAR(100) NOT NULL
);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price], Status) VALUES (1, N'Laptop', 1, 1, 100.00, N'ACTIVE');

CREATE TABLE [dbo].[Orders] (
    [Id] INT PRIMARY KEY,
    [CustomerId] INT NOT NULL
);

CREATE TABLE [OrderLine] (
    [OrderId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL,
    [ProductId] INT NOT NULL
);

CREATE TABLE [Category] (
    [Id] INT PRIMARY KEY
);
