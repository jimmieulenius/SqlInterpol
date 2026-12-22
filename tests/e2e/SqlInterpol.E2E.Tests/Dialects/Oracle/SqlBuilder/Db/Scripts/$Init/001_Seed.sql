CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY
);
INSERT INTO "dbo"."Products" ("Id") VALUES (1);

CREATE TABLE "tbl_orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    "order_total" NUMBER(10, 2) NOT NULL
);
INSERT INTO "tbl_orders" ("Id", "order_total") VALUES (1, 42.50);
