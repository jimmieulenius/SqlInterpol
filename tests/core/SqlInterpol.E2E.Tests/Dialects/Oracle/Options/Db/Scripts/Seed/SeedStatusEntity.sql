CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Users" (
    "Status" VARCHAR2(100) NOT NULL
);
INSERT INTO "dbo"."Users" ("Status") VALUES ('Inactive');
