CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (1, N'Mouse', 1, 10, 25.00);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (2, N'Mousepad', 1, 10, 15.00);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (3, N'Monitor', 1, 20, 299.99);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES (4, N'Keyboard', 1, 30, 89.50);
