DROP SCHEMA IF EXISTS `history`;
CREATE SCHEMA `history`;

CREATE TABLE `history`.`Archive_Products` (
    `Id` INT PRIMARY KEY,
    `PROD_NAME` VARCHAR(100) NOT NULL,
    `IsActive` TINYINT(1) NOT NULL,
    `CategoryId` INT NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL
);

INSERT INTO `history`.`Archive_Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (1, 'Keyboard', 1, 10, 49.99);
INSERT INTO `history`.`Archive_Products` (`Id`, `PROD_NAME`, `IsActive`, `CategoryId`, `Price`) VALUES (2, 'Mouse', 0, 20, 19.99);
