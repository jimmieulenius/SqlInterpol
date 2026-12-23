CREATE TABLE Users (
    Id INT PRIMARY KEY,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    IsActive TINYINT(1) NOT NULL,
    IsDeleted TINYINT(1) NOT NULL
);

INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (1, 'Jane', 'Doe', 1, 0);
INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (2, 'John', 'Smith', 0, 1);

CREATE TABLE TRUE_TABLE (
    CONSTRUE VARCHAR(100) NOT NULL,
    FALSEHOOD VARCHAR(100) NOT NULL,
    IsActive TINYINT(1) NOT NULL
);

INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Yes', 'No', 1);
INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Skip', 'Skip', 0);
