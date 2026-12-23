CREATE OR REPLACE PROCEDURE process_order(p_id INT, p_status VARCHAR(50)) LANGUAGE SQL AS $$ INSERT INTO proc_log (order_id, status) VALUES (p_id, p_status); $$;
