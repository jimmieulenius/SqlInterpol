DROP TABLE IF EXISTS [dbo].[Products];

CREATE TABLE [products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL,
    [CategoryId] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [products] ([Id], [PROD_NAME], [IsActive], [CategoryId], [Price]) VALUES
    (1, N'Keyboard', 1, 10, 49.99),
    (2, N'Mouse', 0, 20, 19.99);
