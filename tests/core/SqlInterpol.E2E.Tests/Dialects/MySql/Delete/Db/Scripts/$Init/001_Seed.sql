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

INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (42, 10, 'Pending', 50.00, 1, '2025-01-01 00:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (99, 20, 'Shipped', 80.00, 2, '2025-01-02 00:00:00');

CREATE TABLE `Category` (
    `Id` INT PRIMARY KEY,
    `Name` VARCHAR(100) NOT NULL,
    `IsActive` TINYINT(1) NOT NULL
);

INSERT INTO `Category` (`Id`, `Name`, `IsActive`) VALUES (10, 'Discontinued', 1);

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL,
    `IsActive` TINYINT(1) NOT NULL,
    `CategoryId` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (1, 'OldKeyboard', 1, 10, 49.99);
INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (2, 'ActiveMouse', 1, 20, 19.99);
