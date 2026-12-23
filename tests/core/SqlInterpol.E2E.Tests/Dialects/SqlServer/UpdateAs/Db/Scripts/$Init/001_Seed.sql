CREATE TABLE [dbo].[Orders] (
    [Id] INT PRIMARY KEY,
    [order_status] NVARCHAR(50) NOT NULL,
    [Total] DECIMAL(10, 2) NOT NULL
);

INSERT INTO [dbo].[Orders] ([Id], [order_status], [Total]) VALUES (1, N'Pending', 25.00);
INSERT INTO [dbo].[Orders] ([Id], [order_status], [Total]) VALUES (2, N'Draft', 10.00);
