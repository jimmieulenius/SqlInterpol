CREATE TABLE Users (
    Id INTEGER PRIMARY KEY,
    FirstName TEXT NOT NULL,
    LastName TEXT NOT NULL,
    IsActive INTEGER NOT NULL,
    IsDeleted INTEGER NOT NULL
);

INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (1, 'Jane', 'Doe', 1, 0);
INSERT INTO Users (Id, FirstName, LastName, IsActive, IsDeleted) VALUES (2, 'John', 'Smith', 0, 1);

CREATE TABLE TRUE_TABLE (
    CONSTRUE TEXT NOT NULL,
    FALSEHOOD TEXT NOT NULL,
    IsActive INTEGER NOT NULL
);

INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Yes', 'No', 1);
INSERT INTO TRUE_TABLE (CONSTRUE, FALSEHOOD, IsActive) VALUES ('Skip', 'Skip', 0);
