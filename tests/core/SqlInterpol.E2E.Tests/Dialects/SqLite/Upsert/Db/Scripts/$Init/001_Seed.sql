CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "CategoryId" INTEGER DEFAULT 1 NOT NULL,
    "Price" REAL DEFAULT 0.00 NOT NULL
);

CREATE TABLE "Users" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Age" INTEGER NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "CategoryId", "Price") VALUES (1, 'OldApple', 1, 5.00);
INSERT INTO "Users" ("Id", "Name", "Age") VALUES (1, 'OldCharlie', 25);
