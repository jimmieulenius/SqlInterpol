CREATE SCHEMA "dbo";

CREATE TABLE "Category" (
    "Id" INT PRIMARY KEY,
    "Name" VARCHAR(100) NOT NULL,
    "IsActive" INT NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Premium', 100);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'Archived', 0);

CREATE TABLE "dbo"."Products" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'BudgetItem', TRUE, 10, 50.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'FlagshipPro', TRUE, 10, 150.00);
