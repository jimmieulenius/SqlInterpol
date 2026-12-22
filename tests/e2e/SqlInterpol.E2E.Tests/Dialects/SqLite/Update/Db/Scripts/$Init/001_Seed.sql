CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    "order_status" TEXT NOT NULL,
    "Total" REAL NOT NULL
);

INSERT INTO "Orders" ("Id", "order_status", "Total") VALUES (42, 'Pending', 25.00);
INSERT INTO "Orders" ("Id", "order_status", "Total") VALUES (99, 'Draft', 10.00);

CREATE TABLE "Category" (
    "Id" INTEGER PRIMARY KEY
);

INSERT INTO "Category" ("Id") VALUES (1);

CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "CategoryId" INTEGER NOT NULL,
    "Price" REAL NOT NULL
);

INSERT INTO "Products" ("Id", "CategoryId", "Price") VALUES (1, 1, 50.00);
INSERT INTO "Products" ("Id", "CategoryId", "Price") VALUES (2, 2, 75.00);
