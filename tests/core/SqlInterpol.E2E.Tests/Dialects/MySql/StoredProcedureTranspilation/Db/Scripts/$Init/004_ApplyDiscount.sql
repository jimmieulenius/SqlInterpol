CREATE PROCEDURE apply_discount(
    IN p_id INT,
    INOUT p_total DECIMAL(18, 2))
BEGIN
    SET p_total = p_total - 15.00;
    INSERT INTO proc_log (order_id, status) VALUES (p_id, 'Discounted');
END;
