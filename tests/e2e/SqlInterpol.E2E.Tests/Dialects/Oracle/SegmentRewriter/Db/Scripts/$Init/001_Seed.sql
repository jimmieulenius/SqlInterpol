CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    IsDeleted NUMBER(10) NOT NULL
);
INSERT INTO "dbo"."Orders" ("Id", IsDeleted) VALUES (42, 0);
INSERT INTO "dbo"."Orders" ("Id", IsDeleted) VALUES (43, 0);
