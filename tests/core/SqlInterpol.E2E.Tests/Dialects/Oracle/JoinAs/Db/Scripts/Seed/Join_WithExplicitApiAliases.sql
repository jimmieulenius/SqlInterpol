CREATE TABLE "PRODUCTS" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "PRODUCTS" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "PRODUCTS" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 0, 20, 19.99);

CREATE TABLE "ORDER_LINES" (
    "OrderId" NUMBER(10) NOT NULL,
    "ProductItemNumber" NUMBER(10) NOT NULL,
    "Quantity" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL,
    "ProductId" NUMBER(10) NOT NULL
);

INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (999, 99, 1, 9.99, 99);
