CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY
);
INSERT INTO "Products" ("Id") VALUES (1);

CREATE TABLE "tbl_orders" (
    "Id" INTEGER PRIMARY KEY,
    "order_total" REAL NOT NULL
);
INSERT INTO "tbl_orders" ("Id", "order_total") VALUES (1, 42.50);
