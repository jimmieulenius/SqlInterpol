CREATE TABLE "OrderLine" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId")
VALUES
    (1, 100, 5, 9.99, 200),
    (2, 101, 10, 14.99, 201),
    (3, 102, 1, 99.99, 202);