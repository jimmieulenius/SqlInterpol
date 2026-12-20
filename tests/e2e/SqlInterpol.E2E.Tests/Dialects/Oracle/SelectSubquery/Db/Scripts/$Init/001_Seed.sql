CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "Category" (
    "Id" NUMBER(10) PRIMARY KEY,
    "Name" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(10) NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Premium', 100);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'Archived', 0);

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'BudgetItem', 1, 10, 50.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'FlagshipPro', 1, 10, 150.00);
