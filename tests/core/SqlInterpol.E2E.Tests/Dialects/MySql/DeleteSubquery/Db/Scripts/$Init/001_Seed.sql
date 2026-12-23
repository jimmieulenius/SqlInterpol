DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Orders` (
    `Id` INT PRIMARY KEY,
    `CustomerId` INT NOT NULL,
    `order_status` VARCHAR(50) NOT NULL,
    `Total` DECIMAL(10, 2) NOT NULL,
    `CategoryId` INT NOT NULL,
    `created_at` DATETIME NOT NULL
);

INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (100, 1, 'Cancelled', 50.00, 10, '2025-01-01 00:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (200, 2, 'Completed', 80.00, 20, '2025-01-02 00:00:00');

CREATE TABLE `OrderLine` (
    `OrderId` INT NOT NULL,
    `ProductItemNumber` INT NOT NULL,
    `Quantity` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL,
    `ProductId` INT NOT NULL
);

INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (100, 1, 2, 25.00, 1);
INSERT INTO `OrderLine` (`OrderId`, `ProductItemNumber`, `Quantity`, `Price`, `ProductId`) VALUES (200, 2, 4, 20.00, 2);
