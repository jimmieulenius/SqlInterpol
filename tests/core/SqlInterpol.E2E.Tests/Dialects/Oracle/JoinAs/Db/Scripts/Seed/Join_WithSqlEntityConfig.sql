CREATE USER "history" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "history"."Archive_Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "IsActive" NUMBER(1) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "Price" NUMBER(10, 2) NOT NULL
);

INSERT INTO "history"."Archive_Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "history"."Archive_Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 0, 20, 19.99);
