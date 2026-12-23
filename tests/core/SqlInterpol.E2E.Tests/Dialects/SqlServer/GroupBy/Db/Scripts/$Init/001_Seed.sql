CREATE TABLE [dbo].[Orders] (
    [Id] INT PRIMARY KEY,
    [CustomerId] INT NOT NULL,
    [order_status] NVARCHAR(50) NOT NULL,
    [Total] DECIMAL(10, 2) NOT NULL,
    [CategoryId] INT NOT NULL,
    [created_at] DATETIME2 NOT NULL
);

INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (1, 100, N'Pending', 50.00, 10, '2025-01-01 10:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (2, 101, N'Pending', 75.00, 10, '2025-01-02 10:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (3, 102, N'Shipped', 120.00, 20, '2025-01-03 10:00:00');
INSERT INTO [dbo].[Orders] ([Id], [CustomerId], [order_status], [Total], [CategoryId], [created_at]) VALUES (4, 103, N'Shipped', 80.00, 10, '2025-01-04 10:00:00');
