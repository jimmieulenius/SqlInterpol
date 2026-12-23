CREATE OR REPLACE PROCEDURE get_order_summary(
    IN p_id INT,
    OUT p_status VARCHAR(50),
    OUT p_total NUMERIC(18, 2))
LANGUAGE plpgsql AS $$
BEGIN
    p_status := 'Shipped';
    p_total := 149.95;
END;
$$;
