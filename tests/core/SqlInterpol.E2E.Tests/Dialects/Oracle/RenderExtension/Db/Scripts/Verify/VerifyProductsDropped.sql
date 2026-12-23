SELECT COUNT(*) AS "Remaining"
FROM all_tables
WHERE owner = 'dbo' AND table_name = 'Products'
