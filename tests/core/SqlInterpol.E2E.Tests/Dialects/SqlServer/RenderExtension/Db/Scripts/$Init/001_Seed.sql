CREATE TABLE [dbo].[Products] (
    [Id] INT PRIMARY KEY,
    [PROD_NAME] NVARCHAR(100) NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME]) VALUES (1, N'Keyboard');
