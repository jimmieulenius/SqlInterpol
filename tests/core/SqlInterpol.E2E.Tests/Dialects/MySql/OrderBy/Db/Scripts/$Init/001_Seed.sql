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

INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (1, 10, 'Pending', 50.00, 1, '2025-01-02 00:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (2, 20, 'Shipped', 150.00, 2, '2025-01-01 00:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (3, 30, 'Delivered', 100.00, 1, '2025-01-03 00:00:00');
