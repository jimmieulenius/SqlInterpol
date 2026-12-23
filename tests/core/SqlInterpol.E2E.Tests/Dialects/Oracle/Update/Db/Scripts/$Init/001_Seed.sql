CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    "order_status" VARCHAR2(50) NOT NULL,
    "Total" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Orders" ("Id", "order_status", "Total") VALUES (42, 'Pending', 25.00);
INSERT INTO "dbo"."Orders" ("Id", "order_status", "Total") VALUES (99, 'Draft', 10.00);

CREATE TABLE "Category" (
    "Id" NUMBER(10) PRIMARY KEY
);

INSERT INTO "Category" ("Id") VALUES (1);

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "CategoryId", "Price") VALUES (1, 1, 50.00);
INSERT INTO "dbo"."Products" ("Id", "CategoryId", "Price") VALUES (2, 2, 75.00);
