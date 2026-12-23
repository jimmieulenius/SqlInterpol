CREATE TABLE "ParamProbes" (
    "Id" NUMBER(10) PRIMARY KEY,
    "NullableCount" NUMBER(19) NULL,
    "Label" VARCHAR2(100) NULL,
    "Payload" RAW(255) NULL,
    "Amount" NUMBER(18, 2) NULL,
    "FlagsInt" NUMBER(19) NULL,
    "FlagsText" VARCHAR2(100) NULL
);

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (1, 100, 'Alpha', NULL, 10.50, 1, 'Read');

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (2, 200, 'Beta', NULL, 20.50, 2, 'Write');

INSERT INTO "ParamProbes" ("Id", "NullableCount", "Label", "Payload", "Amount", "FlagsInt", "FlagsText")
VALUES (3, 300, 'Gamma', NULL, 30.50, 1099511627777, 'Read, Admin');
