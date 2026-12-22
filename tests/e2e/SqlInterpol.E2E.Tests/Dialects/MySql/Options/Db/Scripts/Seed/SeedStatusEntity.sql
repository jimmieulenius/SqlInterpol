DROP SCHEMA IF EXISTS `dbo`;
CREATE SCHEMA `dbo`;

CREATE TABLE `dbo`.`Users` (
    `Status` VARCHAR(100) NOT NULL
);
INSERT INTO `dbo`.`Users` (`Status`) VALUES ('Inactive');
