CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CustomerId" NUMBER(10) NOT NULL,
    "order_status" VARCHAR2(50) NOT NULL,
    "Total" NUMBER(10, 2) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "created_at" TIMESTAMP NOT NULL
);

INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (42, 10, 'Pending', 50.00, 1, TIMESTAMP '2025-01-01 00:00:00');
INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (99, 20, 'Shipped', 80.00, 2, TIMESTAMP '2025-01-02 00:00:00');

CREATE TABLE "Category" (
    "Id" NUMBER(10) PRIMARY KEY,
    "Name" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Discontinued', 1);

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'OldKeyboard', 1, 10, 49.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'ActiveMouse', 1, 20, 19.99);
