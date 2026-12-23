DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Orders` (
    `Id` INT PRIMARY KEY,
    `order_status` VARCHAR(50) NOT NULL,
    `Total` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Orders` (`Id`, `order_status`, `Total`) VALUES (1, 'Pending', 25.00);
INSERT INTO `dbo`.`Orders` (`Id`, `order_status`, `Total`) VALUES (2, 'Draft', 10.00);
