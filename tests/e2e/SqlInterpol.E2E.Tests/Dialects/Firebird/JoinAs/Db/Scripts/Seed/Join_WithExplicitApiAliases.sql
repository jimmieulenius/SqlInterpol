CREATE TABLE "PRODUCTS" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "PRODUCTS" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', TRUE, 10, 49.99);
INSERT INTO "PRODUCTS" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', FALSE, 20, 19.99);

CREATE TABLE "ORDER_LINES" (
    "OrderId" INT NOT NULL,
    "ProductItemNumber" INT NOT NULL,
    "Quantity" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL,
    "ProductId" INT NOT NULL
);

INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (999, 99, 1, 9.99, 99);
