CREATE USER "dbo" NO AUTHENTICATION QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CategoryId" NUMBER(10) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (1, 5);
INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (2, 10);
INSERT INTO "dbo"."Products" ("Id", "CategoryId") VALUES (3, 5);
