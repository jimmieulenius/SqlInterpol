CREATE TABLE "ORDER_LINES" (
    "OrderId" INT NOT NULL,
    "ProductItemNumber" INT NOT NULL,
    "Quantity" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL,
    "ProductId" INT NOT NULL
);

INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (101, 2, 5, 19.99, 2);
