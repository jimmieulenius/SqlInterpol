CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Hardware', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'Unused', 0);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 1, 10, 20.01);
