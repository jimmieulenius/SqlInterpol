CREATE TABLE "Products" (
    "Id" INTEGER NOT NULL,
    "PROD_NAME" TEXT NOT NULL,
    "CategoryId" INTEGER NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "CategoryId") VALUES (1, 'Keyboard', 10);
INSERT INTO "Products" ("Id", "PROD_NAME", "CategoryId") VALUES (2, 'Mouse', 20);

CREATE TABLE "tbl_complex_products" (
    "Id" INTEGER PRIMARY KEY,
    "Category" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Status" TEXT NOT NULL
);

INSERT INTO "tbl_complex_products" ("Id", "Category", "Name", "Status") VALUES (1, 'Hardware', 'Keyboard', 'Active');
INSERT INTO "tbl_complex_products" ("Id", "Category", "Name", "Status") VALUES (2, 'Accessories', 'Mouse', 'Inactive');
