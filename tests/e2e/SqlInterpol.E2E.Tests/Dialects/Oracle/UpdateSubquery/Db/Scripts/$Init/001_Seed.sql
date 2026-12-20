CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'TargetItem', 1, 5, 25.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'FreeItem', 1, 5, 0.00);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'OtherCategory', 1, 10, 40.00);
