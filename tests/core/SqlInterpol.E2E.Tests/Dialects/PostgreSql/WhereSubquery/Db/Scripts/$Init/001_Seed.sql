CREATE SCHEMA "dbo";

CREATE TABLE "Category" (
    "Id" INT PRIMARY KEY,
    "Name" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'ActiveHardware', TRUE);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'FreewareOnly', TRUE);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (30, 'NoProducts', FALSE);

CREATE TABLE "dbo"."Products" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', TRUE, 10, 49.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', TRUE, 10, 19.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Promo', FALSE, 20, 0.00);
