DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Products` (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL
);

INSERT INTO `dbo`.`Products` (`Id`, `PROD_NAME`) VALUES (1, 'Keyboard');

CREATE TABLE Products (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL
);
INSERT INTO Products (`Id`, `PROD_NAME`) VALUES (1, 'Keyboard');
