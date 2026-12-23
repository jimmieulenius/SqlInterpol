CREATE SCHEMA "dbo";

CREATE TABLE "dbo"."Products" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', TRUE, 10, 49.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Keyboard', TRUE, 10, 59.99);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Mouse', FALSE, 20, 19.99);
