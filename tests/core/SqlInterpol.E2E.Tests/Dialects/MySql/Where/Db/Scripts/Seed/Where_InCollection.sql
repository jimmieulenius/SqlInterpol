DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `CategoryId` INT NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`) VALUES
    (1, 10),
    (2, 15),
    (3, 20),
    (4, 25),
    (5, 30);
