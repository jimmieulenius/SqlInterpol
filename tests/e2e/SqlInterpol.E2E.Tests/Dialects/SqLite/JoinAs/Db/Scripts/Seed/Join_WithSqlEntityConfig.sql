CREATE TABLE "Archive_Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Archive_Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "Archive_Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Mouse', 0, 20, 19.99);
