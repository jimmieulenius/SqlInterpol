CREATE TABLE "OrderLine" (
    "OrderId" NUMBER(10) NOT NULL,
    "ProductItemNumber" NUMBER(10) NOT NULL,
    "Quantity" NUMBER(10) NOT NULL,
    "Price" NUMBER(18, 2) NOT NULL,
    "ProductId" NUMBER(10) NOT NULL,
    CONSTRAINT "PK_OrderLine" PRIMARY KEY ("OrderId", "ProductItemNumber")
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (1, 100, 5, 9.99, 200);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (2, 101, 10, 14.99, 201);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (3, 102, 1, 99.99, 202);