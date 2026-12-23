CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [CategoryId] INT DEFAULT 1 NOT NULL,
    [Price] DECIMAL(10, 2) DEFAULT 0.00 NOT NULL
);

CREATE TABLE [Users] (
    [Id] INT PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [Age] INT NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [CategoryId], [Price]) VALUES (1, N'OldApple', 1, 5.00);
INSERT INTO [Users] ([Id], [Name], [Age]) VALUES (1, N'OldCharlie', 25);
