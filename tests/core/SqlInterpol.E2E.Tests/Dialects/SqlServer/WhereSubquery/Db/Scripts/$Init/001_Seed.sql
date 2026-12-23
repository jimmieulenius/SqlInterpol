CREATE TABLE [Category] (
    [Id] INT PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL
);

INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (10, N'ActiveHardware', 1);
INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (20, N'FreewareOnly', 1);
INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (30, N'NoProducts', 0);

CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (1, N'Keyboard', 1, 10, 49.99);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (2, N'Mouse', 1, 10, 19.99);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (3, N'Promo', 0, 20, 0.00);
