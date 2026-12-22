DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY
);
INSERT INTO `dbo`.`Products` (`Id`) VALUES (1);

CREATE TABLE `tbl_orders` (
    `Id` INT PRIMARY KEY,
    `order_total` DECIMAL(10, 2) NOT NULL
);
INSERT INTO `tbl_orders` (`Id`, `order_total`) VALUES (1, 42.50);
