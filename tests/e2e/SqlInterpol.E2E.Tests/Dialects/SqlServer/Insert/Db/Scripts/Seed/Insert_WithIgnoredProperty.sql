DROP TABLE [dbo].[Products];

CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [IsActive] BIT NOT NULL DEFAULT 0,
    [CategoryId] INT NOT NULL DEFAULT 0,
    [Price] DECIMAL(10, 2) NOT NULL DEFAULT 0
);
