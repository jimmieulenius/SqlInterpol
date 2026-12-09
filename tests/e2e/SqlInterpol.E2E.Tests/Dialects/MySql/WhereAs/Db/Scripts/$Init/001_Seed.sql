DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `CategoryId` INT NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`) VALUES (1, 5);
INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`) VALUES (2, 10);
INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`) VALUES (3, 5);
