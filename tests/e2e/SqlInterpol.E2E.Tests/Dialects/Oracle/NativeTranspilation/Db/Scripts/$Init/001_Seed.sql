CREATE TABLE Users (
    Id NUMBER(10) PRIMARY KEY,
    FirstName VARCHAR2(100) NOT NULL,
    LastName VARCHAR2(100) NOT NULL,
    IsActive NUMBER(1) NOT NULL,
    IsDeleted NUMBER(1) NOT NULL
);

INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (1, 'Jane', 'Doe', 1, 0);
INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (2, 'John', 'Smith', 0, 1);

CREATE TABLE TRUE_TABLE (
    CONSTRUE VARCHAR2(100) NOT NULL,
    FALSEHOOD VARCHAR2(100) NOT NULL,
    IsActive NUMBER(1) NOT NULL
);

INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Yes', 'No', 1);
INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Skip', 'Skip', 0);
