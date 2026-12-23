CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Keycaps', 1, 10, 19.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Mouse', 1, 20, 29.99);
