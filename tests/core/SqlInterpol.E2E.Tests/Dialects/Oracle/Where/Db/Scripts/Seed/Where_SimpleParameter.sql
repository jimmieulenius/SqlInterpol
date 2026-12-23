CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CategoryId" NUMBER(10) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (1, 10);
INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (42, 20);
INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (99, 30);
