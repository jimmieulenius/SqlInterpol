CREATE TABLE "ORDER_LINES" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES
    (100, 1, 2, 49.99, 1),
    (101, 2, 5, 19.99, 2);
