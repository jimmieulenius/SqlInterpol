DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Orders` (
    `Id` INT PRIMARY KEY,
    `order_status` VARCHAR(50) NOT NULL,
    `Total` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Orders` (`Id`, `order_status`, `Total`) VALUES (42, 'Pending', 25.00);
INSERT INTO `dbo`.`Orders` (`Id`, `order_status`, `Total`) VALUES (99, 'Draft', 10.00);

CREATE TABLE `Category` (
    `Id` INT PRIMARY KEY
);

INSERT INTO `Category` (`Id`) VALUES (1);

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `CategoryId` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`, `Price`) VALUES (1, 1, 50.00);
INSERT INTO `dbo`.`Products` (`Id`, `CategoryId`, `Price`) VALUES (2, 2, 75.00);
