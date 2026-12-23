CREATE TABLE [ParamProbes] (
    [Id] INT PRIMARY KEY,
    [NullableCount] BIGINT NULL,
    [Label] NVARCHAR(100) NULL,
    [Payload] VARBINARY(MAX) NULL,
    [Amount] DECIMAL(18, 2) NULL,
    [FlagsInt] BIGINT NULL,
    [FlagsText] NVARCHAR(100) NULL
);

INSERT INTO [ParamProbes] ([Id], [NullableCount], [Label], [Payload], [Amount], [FlagsInt], [FlagsText])
VALUES
    (1, 100, N'Alpha', NULL, 10.50, 1, N'Read'),
    (2, 200, N'Beta',  NULL, 20.50, 2, N'Write'),
    (3, 300, N'Gamma', NULL, 30.50, 1099511627777, N'Read, Admin');
