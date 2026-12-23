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

INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (1, 100, 'Pending', 50.00, 10, '2025-01-01 10:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (2, 101, 'Pending', 75.00, 10, '2025-01-02 10:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (3, 102, 'Shipped', 120.00, 20, '2025-01-03 10:00:00');
INSERT INTO `dbo`.`Orders` (`Id`, `CustomerId`, `order_status`, `Total`, `CategoryId`, `created_at`) VALUES (4, 103, 'Shipped', 80.00, 10, '2025-01-04 10:00:00');
