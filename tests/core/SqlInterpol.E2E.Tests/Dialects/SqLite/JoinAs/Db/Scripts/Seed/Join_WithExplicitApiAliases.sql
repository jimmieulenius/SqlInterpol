CREATE TABLE "order_lines" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "order_lines" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "order_lines" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (999, 99, 1, 9.99, 99);
