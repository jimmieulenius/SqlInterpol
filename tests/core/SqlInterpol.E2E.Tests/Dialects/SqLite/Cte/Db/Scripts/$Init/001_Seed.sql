CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (1, 'Electronics', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (2, 'EmptyCategory', 0);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Laptop', 1, 1, 120.00);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Cable', 1, 1, 30.00);
