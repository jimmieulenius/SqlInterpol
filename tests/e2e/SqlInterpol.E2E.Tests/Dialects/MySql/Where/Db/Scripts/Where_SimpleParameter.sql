DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `CategoryId` INT NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`) VALUES
    (1, 10),
    (42, 20),
    (99, 30);
