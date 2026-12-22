CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "CustomerId" INTEGER NOT NULL,
    "order_status" TEXT NOT NULL,
    "Total" REAL NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL
);

INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (42, 10, 'Pending', 50.00, 1, '2025-01-01 00:00:00');
INSERT INTO "Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (99, 20, 'Shipped', 80.00, 2, '2025-01-02 00:00:00');

CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL
);

INSERT INTO "Category" ("Id", "Name", "IsActive") VALUES (10, 'Discontinued', 1);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "PROD_NAME" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (1, 'OldKeyboard', 1, 10, 49.99);
INSERT INTO "Products" ("Id", "PROD_NAME", "IsActive", "CategoryId", "Price") VALUES (2, 'ActiveMouse', 1, 20, 19.99);
