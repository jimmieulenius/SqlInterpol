CREATE TABLE "Orders" (
    "Id" INT PRIMARY KEY,
    IsDeleted INT NOT NULL
);
INSERT INTO "Orders" ("Id", IsDeleted) VALUES (42, 0);
INSERT INTO "Orders" ("Id", IsDeleted) VALUES (43, 0);
