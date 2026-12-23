CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "CustomerId" INTEGER NOT NULL,
    "order_status" TEXT NOT NULL,
    "Total" REAL NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL
);

INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (100, 1, 'Cancelled', 50.00, 10, '2025-01-01 00:00:00');
INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (200, 2, 'Completed', 80.00, 20, '2025-01-02 00:00:00');

CREATE TABLE "OrderLine" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 25.00, 1);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (200, 2, 4, 20.00, 2);
