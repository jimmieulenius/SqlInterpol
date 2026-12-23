CREATE TABLE Users (
    Id INT PRIMARY KEY,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    IsActive BIT NOT NULL,
    IsDeleted BIT NOT NULL
);

INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (1, N'Jane', N'Doe', 1, 0);
INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (2, N'John', N'Smith', 0, 1);

CREATE TABLE TRUE_TABLE (
    CONSTRUE NVARCHAR(100) NOT NULL,
    FALSEHOOD NVARCHAR(100) NOT NULL,
    IsActive BIT NOT NULL
);

INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES (N'Yes', N'No', 1);
INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES (N'Skip', N'Skip', 0);
