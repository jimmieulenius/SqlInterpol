CREATE TABLE "Products" (
    "Id" INTEGER PRIMARY KEY,
    "CategoryId" INTEGER NOT NULL
);

INSERT INTO "Products" ("Id", "CategoryId") VALUES
    (1, 10),
    (2, 15),
    (3, 20),
    (4, 25),
    (5, 30);
