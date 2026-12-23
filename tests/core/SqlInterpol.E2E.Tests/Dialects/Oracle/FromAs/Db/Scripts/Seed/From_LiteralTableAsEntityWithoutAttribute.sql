CREATE TABLE "ORDER_LINES" (
    "OrderId" NUMBER(10) NOT NULL,
    "ProductItemNumber" NUMBER(10) NOT NULL,
    "Quantity" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL,
    "ProductId" NUMBER(10) NOT NULL
);

INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "ORDER_LINES" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (101, 2, 5, 19.99, 2);
