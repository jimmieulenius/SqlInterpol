CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "Category" (
    "Id" NUMBER(10) PRIMARY KEY,
    "Name" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'ActiveHardware', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'FreewareOnly', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (30, 'NoProducts', 0);

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 1, 10, 19.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Promo', 0, 20, 0.00);
