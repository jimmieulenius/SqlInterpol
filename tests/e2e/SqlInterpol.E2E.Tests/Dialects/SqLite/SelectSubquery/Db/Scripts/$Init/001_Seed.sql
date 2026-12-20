CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Premium', 100);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'Archived', 0);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'BudgetItem', 1, 10, 50.00);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'FlagshipPro', 1, 10, 150.00);
