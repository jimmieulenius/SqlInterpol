DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL,
    `IsActive` TINYINT(1) NOT NULL,
    `CategoryId` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (1, 'O''Connor', 1, 1, 10.00);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (2, 'Item /* Note */ -- 1', 1, 2, 20.00);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (3, 'INSERT VALUES RETURNING FOR UPDATE', 1, 3, 30.00);
