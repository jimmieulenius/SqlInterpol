CREATE TABLE "ParamProbes" (
    "Id" INT PRIMARY KEY,
    "NullableCount" BIGINT,
    "Label" VARCHAR(100),
    "Payload" BLOB SUB_TYPE BINARY,
    "Amount" DECIMAL(18, 2),
    "FlagsInt" BIGINT,
    "FlagsText" VARCHAR(100)
);

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (1, 100, 'Alpha', NULL, 10.50, 1, 'Read');

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (2, 200, 'Beta', NULL, 20.50, 2, 'Write');

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (3, 300, 'Gamma', NULL, 30.50, 1099511627777, 'Read, Admin');
