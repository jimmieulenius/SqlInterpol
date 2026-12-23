DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL,
    `IsActive` TINYINT(1) NOT NULL,
    `CategoryId` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (2, 'Keyboard', 1, 10, 59.99);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (3, 'Mouse', 0, 20, 19.99);
