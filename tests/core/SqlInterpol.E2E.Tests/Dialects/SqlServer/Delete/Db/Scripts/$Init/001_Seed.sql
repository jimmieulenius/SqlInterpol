CREATE TABLE [dbo].[Orders] (
    [Id] INT PRIMARY KEY,
    [CustomerId] INT NOT NULL,
    [order_status] NVARCHAR(50) NOT NULL,
    [Total] DECIMAL(10, 2) NOT NULL,
    [CategoryId] INT NOT NULL,
    [created_at] DATETIME2 NOT NULL
);

INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (42, 10, N'Pending', 50.00, 1, '2025-01-01 00:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (99, 20, N'Shipped', 80.00, 2, '2025-01-02 00:00:00');

CREATE TABLE [Category] (
    [Id] INT PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL
);

INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (10, N'Discontinued', 1);

CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (1, N'OldKeyboard', 1, 10, 49.99);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (2, N'ActiveMouse', 1, 20, 19.99);
