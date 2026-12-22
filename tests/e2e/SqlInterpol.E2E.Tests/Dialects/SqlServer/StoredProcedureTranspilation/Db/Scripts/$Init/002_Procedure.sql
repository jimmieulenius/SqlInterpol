CREATE PROCEDURE process_order @p_id INT, @p_status NVARCHAR(50) AS BEGIN INSERT INTO proc_log (order_id, status) VALUES (@p_id, @p_status); END
