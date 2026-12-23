CREATE SCHEMA "dbo";

CREATE TABLE "dbo"."Products" (
    "Id" INT PRIMARY KEY,
    "PROD_NAME" VARCHAR(100) NOT NULL,
    "IsActive" BOOLEAN NOT NULL,
    "CategoryId" INT NOT NULL,
    "Price" DECIMAL(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Product 01', TRUE, 1, 10.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Product 02', FALSE, 2, 20.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Product 03', TRUE, 3, 30.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (4, 'Product 04', FALSE, 1, 40.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (5, 'Product 05', TRUE, 2, 50.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (6, 'Product 06', FALSE, 3, 60.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (7, 'Product 07', TRUE, 1, 70.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (8, 'Product 08', FALSE, 2, 80.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (9, 'Product 09', TRUE, 3, 90.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (10, 'Product 10', FALSE, 1, 100.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (11, 'Product 11', TRUE, 2, 110.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (12, 'Product 12', FALSE, 3, 120.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (13, 'Product 13', TRUE, 1, 130.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (14, 'Product 14', FALSE, 2, 140.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (15, 'Product 15', TRUE, 3, 150.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (16, 'Product 16', FALSE, 1, 160.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (17, 'Product 17', TRUE, 2, 170.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (18, 'Product 18', FALSE, 3, 180.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (19, 'Product 19', TRUE, 1, 190.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (20, 'Product 20', FALSE, 2, 200.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (21, 'Product 21', TRUE, 3, 210.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (22, 'Product 22', FALSE, 1, 220.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (23, 'Product 23', TRUE, 2, 230.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (24, 'Product 24', FALSE, 3, 240.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (25, 'Product 25', TRUE, 1, 250.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (26, 'Product 26', FALSE, 2, 260.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (27, 'Product 27', TRUE, 3, 270.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (28, 'Product 28', FALSE, 1, 280.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (29, 'Product 29', TRUE, 2, 290.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (30, 'Product 30', FALSE, 3, 300.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (31, 'Product 31', TRUE, 1, 310.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (32, 'Product 32', FALSE, 2, 320.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (33, 'Product 33', TRUE, 3, 330.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (34, 'Product 34', FALSE, 1, 340.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (35, 'Product 35', TRUE, 2, 350.00);
