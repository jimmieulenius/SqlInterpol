CREATE SCHEMA "dbo";

CREATE TABLE "Category" (
    "Id" INT PRIMARY KEY,
    "Name" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (1, 'Electronics', TRUE);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (2, 'EmptyCategory', FALSE);

CREATE TABLE "dbo"."Products" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Laptop', TRUE, 1, 120.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Cable', TRUE, 1, 30.00);
