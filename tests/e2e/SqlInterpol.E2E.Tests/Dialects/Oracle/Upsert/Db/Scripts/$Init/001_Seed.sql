CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "CategoryId" NUMBER(10) DEFAULT 1 NOT NULL,
    "Price" NUMBER(10, 2) DEFAULT 0.00 NOT NULL
);

CREATE TABLE "Users" (
    "Id" NUMBER(10) PRIMARY KEY,
    "Name" VARCHAR2(100) NOT NULL,
    "Age" NUMBER(10) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "CategoryId", "Price") VALUES (1, 'OldApple', 1, 5.00);
INSERT INTO "Users" ("Id", "Name", "Age") VALUES (1, 'OldCharlie', 25);
