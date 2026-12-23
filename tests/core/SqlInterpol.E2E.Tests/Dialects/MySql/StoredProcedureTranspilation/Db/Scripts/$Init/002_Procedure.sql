CREATE PROCEDURE process_order(IN p_id INT, IN p_status VARCHAR(50)) BEGIN INSERT INTO proc_log (order_id, status) VALUES (p_id, p_status); END;
