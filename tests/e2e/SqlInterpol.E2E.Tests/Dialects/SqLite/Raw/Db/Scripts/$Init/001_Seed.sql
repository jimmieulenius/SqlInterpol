CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    Status TEXT NOT NULL
);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price", Status) VALUES (1, 'Laptop', 1, 1, 100.00, 'ACTIVE');

CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "CustomerId" INTEGER NOT NULL
);

CREATE TABLE "OrderLine" (
    "OrderId" INTEGER NOT NULL,
    "Price" REAL NOT NULL,
    "ProductId" INTEGER NOT NULL
);

CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY
);
