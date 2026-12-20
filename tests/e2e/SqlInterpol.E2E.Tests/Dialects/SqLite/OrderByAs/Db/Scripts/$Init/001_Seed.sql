CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Mouse', 0, 20, 19.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Adapter', 1, 30, 14.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Keyboard', 1, 10, 49.99);
