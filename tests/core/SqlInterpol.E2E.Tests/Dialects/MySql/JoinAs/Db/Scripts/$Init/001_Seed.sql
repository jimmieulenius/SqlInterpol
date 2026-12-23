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
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (2, 'Keycap Set', 1, 10, 19.99);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (3, 'Monitor', 0, 20, 199.99);

CREATE TABLE `OrderLine` (
    `OrderId` INT NOT NULL,
    `ProductItemNumber` INT NOT NULL,
    `Quantity` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL,
    `ProductId` INT NOT NULL
);

INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (100, 1, 2, 49.99, 1);
INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (999, 99, 1, 9.99, 99);
