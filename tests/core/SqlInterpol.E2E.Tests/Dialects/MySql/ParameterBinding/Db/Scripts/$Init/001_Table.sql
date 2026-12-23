CREATE TABLE `ParamProbes` (
    `Id` INT PRIMARY KEY,
    `NullableCount` BIGINT NULL,
    `Label` VARCHAR(100) NULL,
    `Payload` VARBINARY(255) NULL,
    `Amount` DECIMAL(18, 2) NULL,
    `FlagsInt` BIGINT NULL,
    `FlagsText` VARCHAR(100) NULL
);

INSERT INTO `ParamProbes` (`Id`, `NullableCount`, `Label`, `Payload`, `Amount`, `FlagsInt`, `FlagsText`)
VALUES
    (1, 100, 'Alpha', NULL, 10.50, 1, 'Read'),
    (2, 200, 'Beta',  NULL, 20.50, 2, 'Write'),
    (3, 300, 'Gamma', NULL, 30.50, 1099511627777, 'Read, Admin');
