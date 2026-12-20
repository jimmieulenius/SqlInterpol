CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'Keycap Set', 1, 10, 19.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (3, 'Monitor', 0, 20, 199.99);

CREATE TABLE "OrderLine" (
    "OrderId" INTEGER NOT NULL,
    "ProductItemNumber" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (100, 1, 2, 49.99, 1);
INSERT INTO "OrderLine" ("OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId") VALUES (999, 99, 1, 9.99, 99);
