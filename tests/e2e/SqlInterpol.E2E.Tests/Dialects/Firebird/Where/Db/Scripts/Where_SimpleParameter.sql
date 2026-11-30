CREATE TABLE "Products" (
    "Id" INT PRIMARY KEY,
    "CategoryId" INT NOT NULL
);

INSERT INTO "Products" ("Id", "CategoryId") VALUES (1, 10);
INSERT INTO "Products" ("Id", "CategoryId") VALUES (42, 20);
INSERT INTO "Products" ("Id", "CategoryId") VALUES (99, 30);
