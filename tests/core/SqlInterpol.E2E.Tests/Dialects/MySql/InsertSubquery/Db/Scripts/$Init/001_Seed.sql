DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Orders` (
    `Id` INT PRIMARY KEY,
    `CustomerId` INT NULL,
    `order_status` VARCHAR(50) NULL,
    `Total` DECIMAL(10, 2) NOT NULL,
    `CategoryId` INT NULL,
    `created_at` DATETIME NULL
);

CREATE TABLE `OrderLine` (
    `OrderId` INT NOT NULL,
    `ProductItemNumber` INT NOT NULL,
    `Quantity` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL,
    `ProductId` INT NOT NULL
);

INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (100, 1, 5, 19.99, 10);
INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (200, 2, 9, 29.99, 20);
