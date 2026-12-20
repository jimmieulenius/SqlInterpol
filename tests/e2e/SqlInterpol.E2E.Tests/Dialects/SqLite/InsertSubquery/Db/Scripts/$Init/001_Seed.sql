CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "CustomerId" INTEGER NULL,
    "order_status" TEXT NULL,
    "Total" REAL NOT NULL,
    "CategoryId" INTEGER NULL,
    "created_at" TEXT NULL
);

CREATE TABLE "OrderLine" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 5, 19.99, 10);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (200, 2, 9, 29.99, 20);
