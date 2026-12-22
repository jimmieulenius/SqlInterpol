CREATE SCHEMA "dbo";

CREATE TABLE "dbo"."Orders" (
    "Id" INT PRIMARY KEY,
    "CustomerId" INT DEFAULT 0 NOT NULL
);
