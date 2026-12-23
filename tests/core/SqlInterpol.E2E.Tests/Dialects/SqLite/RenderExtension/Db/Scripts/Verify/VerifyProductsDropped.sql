SELECT COUNT(*) AS "Remaining"
FROM sqlite_master
WHERE type = 'table' AND name = 'Products';
