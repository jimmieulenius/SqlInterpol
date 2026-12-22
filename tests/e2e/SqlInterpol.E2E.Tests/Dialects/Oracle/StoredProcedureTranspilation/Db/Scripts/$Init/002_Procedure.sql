CREATE OR REPLACE PROCEDURE process_order(p_id IN NUMBER, p_status IN VARCHAR2) AS BEGIN INSERT INTO proc_log (order_id, status) VALUES (p_id, p_status); END;
