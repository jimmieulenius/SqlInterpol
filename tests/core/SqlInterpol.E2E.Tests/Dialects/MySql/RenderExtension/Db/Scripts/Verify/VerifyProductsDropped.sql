SELECT COUNT(*) AS `Remaining`
FROM information_schema.tables
WHERE table_schema = 'dbo' AND table_name = 'Products';
