CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CustomerId" NUMBER(10) NOT NULL,
    "order_status" VARCHAR2(50) NOT NULL,
    "Total" NUMBER(10, 2) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "created_at" TIMESTAMP NOT NULL
);

INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (100, 1, 'Cancelled', 50.00, 10, TIMESTAMP '2025-01-01 00:00:00');
INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (200, 2, 'Completed', 80.00, 20, TIMESTAMP '2025-01-02 00:00:00');

CREATE TABLE "OrderLine" (
    "OrderId" NUMBER(10) NOT NULL,
    "ProductItemNumber" NUMBER(10) NOT NULL,
    "Quantity" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL,
    "ProductId" NUMBER(10) NOT NULL
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 25.00, 1);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (200, 2, 4, 20.00, 2);
