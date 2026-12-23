CREATE USER "dbo" NO AUTHENTICATION QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Products" (
    "Id" NUMBER(10) NOT NULL,
    "PROD_NAME" VARCHAR2(100) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL
);

INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "CategoryId") VALUES (1, 'Keyboard', 10);
INSERT INTO "dbo"."Products" ("Id", "PROD_NAME", "CategoryId") VALUES (2, 'Mouse', 20);

CREATE TABLE "tbl_complex_products" (
    "Id" NUMBER(10) PRIMARY KEY,
    "Category" VARCHAR2(100) NOT NULL,
    "Name" VARCHAR2(100) NOT NULL,
    "Status" VARCHAR2(100) NOT NULL
);

INSERT INTO "tbl_complex_products" ("Id", "Category", "Name", "Status") VALUES (1, 'Hardware', 'Keyboard', 'Active');
INSERT INTO "tbl_complex_products" ("Id", "Category", "Name", "Status") VALUES (2, 'Accessories', 'Mouse', 'Inactive');
