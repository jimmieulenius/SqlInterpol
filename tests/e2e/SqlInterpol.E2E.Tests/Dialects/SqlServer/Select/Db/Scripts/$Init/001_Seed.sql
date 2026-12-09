CREATE TABLE [dbo].[Products] (
    [Id] INT NOT NULL,
    [PROD_NAME] NVARCHAR(100) NOT NULL,
    [CategoryId] INT NOT NULL
);

INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [CategoryId]) VALUES (1, 'Keyboard', 10);
INSERT INTO [dbo].[Products] ([Id], [PROD_NAME], [CategoryId]) VALUES (2, 'Mouse', 20);

CREATE TABLE [tbl_complex_products] (
    [Id] INT PRIMARY KEY,
    [Category] NVARCHAR(100) NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Status] NVARCHAR(100) NOT NULL
);

INSERT INTO [tbl_complex_products] ([Id], [Category], [Name], [Status]) VALUES (1, 'Hardware', 'Keyboard', 'Active');
INSERT INTO [tbl_complex_products] ([Id], [Category], [Name], [Status]) VALUES (2, 'Accessories', 'Mouse', 'Inactive');
