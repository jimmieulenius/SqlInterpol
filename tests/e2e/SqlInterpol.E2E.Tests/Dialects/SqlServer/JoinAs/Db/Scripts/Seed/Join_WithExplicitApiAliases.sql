CREATE TABLE [order_lines] (
    [OrderId] INT NOT NULL,
    [ProductItemNumber] INT NOT NULL,
    [Quantity] INT NOT NULL,
    [Price] DECIMAL(10, 2) NOT NULL,
    [ProductId] INT NOT NULL
);

INSERT INTO [order_lines] ([OrderId], [ProductItemNumber], [Quantity], [Price], [ProductId]) VALUES (100, 1, 2, 49.99, 1);
INSERT INTO [order_lines] ([OrderId], [ProductItemNumber], [Quantity], [Price], [ProductId]) VALUES (999, 99, 1, 9.99, 99);
