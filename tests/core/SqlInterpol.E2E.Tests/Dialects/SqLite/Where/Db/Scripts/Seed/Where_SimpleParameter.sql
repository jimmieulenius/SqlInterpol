CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "CategoryId" INTEGER NOT NULL
);

INSERT INTO "Products" ("Id", "CategoryId") VALUES
    (1, 10),
    (42, 20),
    (99, 30);
