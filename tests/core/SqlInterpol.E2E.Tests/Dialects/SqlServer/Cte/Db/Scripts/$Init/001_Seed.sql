CREATE TABLE [Category] (
    [Id] INT PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL
);

INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (1, N'Electronics', 1);
INSERT INTO [Category] ([Id], [Name], [IsActive]) VALUES (2, N'EmptyCategory', 0);

CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (1, N'Laptop', 1, 1, 120.00);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (2, N'Cable', 1, 1, 30.00);
