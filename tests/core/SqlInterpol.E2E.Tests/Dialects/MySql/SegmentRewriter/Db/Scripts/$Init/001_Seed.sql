DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Orders` (
    `Id` INT PRIMARY KEY,
    IsDeleted INT NOT NULL
);
INSERT INTO `dbo`.`Orders` (`Id`, IsDeleted) VALUES (42, 0);
INSERT INTO `dbo`.`Orders` (`Id`, IsDeleted) VALUES (43, 0);
