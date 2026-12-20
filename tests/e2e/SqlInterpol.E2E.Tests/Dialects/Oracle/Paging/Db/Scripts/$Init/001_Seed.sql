CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Product 01', 1, 1, 10.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Product 02', 0, 2, 20.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Product 03', 1, 3, 30.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (4, 'Product 04', 0, 1, 40.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (5, 'Product 05', 1, 2, 50.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (6, 'Product 06', 0, 3, 60.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (7, 'Product 07', 1, 1, 70.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (8, 'Product 08', 0, 2, 80.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (9, 'Product 09', 1, 3, 90.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (10, 'Product 10', 0, 1, 100.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (11, 'Product 11', 1, 2, 110.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (12, 'Product 12', 0, 3, 120.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (13, 'Product 13', 1, 1, 130.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (14, 'Product 14', 0, 2, 140.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (15, 'Product 15', 1, 3, 150.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (16, 'Product 16', 0, 1, 160.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (17, 'Product 17', 1, 2, 170.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (18, 'Product 18', 0, 3, 180.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (19, 'Product 19', 1, 1, 190.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (20, 'Product 20', 0, 2, 200.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (21, 'Product 21', 1, 3, 210.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (22, 'Product 22', 0, 1, 220.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (23, 'Product 23', 1, 2, 230.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (24, 'Product 24', 0, 3, 240.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (25, 'Product 25', 1, 1, 250.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (26, 'Product 26', 0, 2, 260.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (27, 'Product 27', 1, 3, 270.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (28, 'Product 28', 0, 1, 280.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (29, 'Product 29', 1, 2, 290.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (30, 'Product 30', 0, 3, 300.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (31, 'Product 31', 1, 1, 310.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (32, 'Product 32', 0, 2, 320.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (33, 'Product 33', 1, 3, 330.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (34, 'Product 34', 0, 1, 340.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (35, 'Product 35', 1, 2, 350.00);
