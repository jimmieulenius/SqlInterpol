CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'ActiveHardware', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (20, 'FreewareOnly', 1);
INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (30, 'NoProducts', 0);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 1, 10, 19.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Promo', 0, 20, 0.00);
