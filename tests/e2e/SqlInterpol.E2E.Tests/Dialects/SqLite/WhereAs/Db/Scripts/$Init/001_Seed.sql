CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "CategoryId" INTEGER NOT NULL
);

INSERT INTO "Products" ("Id", "CategoryId") VALUES (1, 5);
INSERT INTO "Products" ("Id", "CategoryId") VALUES (2, 10);
INSERT INTO "Products" ("Id", "CategoryId") VALUES (3, 5);
