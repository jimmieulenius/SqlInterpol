EXEC(N'CREATE SCHEMA [MySchema]');

CREATE TABLE [MySchema].[MyTable] (
    [Id] INT NOT NULL
);

INSERT INTO [MySchema].[MyTable] ([Id]) VALUES (1);