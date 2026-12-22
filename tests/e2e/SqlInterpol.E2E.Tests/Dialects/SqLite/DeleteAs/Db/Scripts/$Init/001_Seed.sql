CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "CustomerId" INTEGER NOT NULL,
    "order_status" TEXT NOT NULL,
    "Total" REAL NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL
);

INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (42, 10, 'Pending', 50.00, 1, '2025-01-01 00:00:00');
INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (99, 20, 'Shipped', 80.00, 2, '2025-01-02 00:00:00');
