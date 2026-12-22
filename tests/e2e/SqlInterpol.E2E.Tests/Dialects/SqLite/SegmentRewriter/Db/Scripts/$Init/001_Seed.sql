CREATE TABLE "Orders" (
    "Id" INTEGER PRIMARY KEY,
    IsDeleted INTEGER NOT NULL
);
INSERT INTO "Orders" ("Id", IsDeleted) VALUES (42, 0);
INSERT INTO "Orders" ("Id", IsDeleted) VALUES (43, 0);
