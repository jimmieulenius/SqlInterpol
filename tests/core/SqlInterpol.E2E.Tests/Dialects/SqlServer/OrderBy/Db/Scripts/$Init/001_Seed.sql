CREATE TABLE [dbo].[Orders] (
    [Id] INT PRIMARY KEY,
    [CustomerId] INT NOT NULL,
    [order_status] NVARCHAR(50) NOT NULL,
    [Total] DECIMAL(10, 2) NOT NULL,
    [CategoryId] INT NOT NULL,
    [created_at] DATETIME2 NOT NULL
);

INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (1, 10, N'Pending', 50.00, 1, '2025-01-02 00:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (2, 20, N'Shipped', 150.00, 2, '2025-01-01 00:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (3, 30, N'Delivered', 100.00, 1, '2025-01-03 00:00:00');
