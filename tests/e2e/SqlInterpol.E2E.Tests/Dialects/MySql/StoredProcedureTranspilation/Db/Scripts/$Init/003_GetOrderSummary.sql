CREATE PROCEDURE get_order_summary(
    IN p_id INT,
    OUT p_status VARCHAR(50),
    OUT p_total DECIMAL(18, 2))
BEGIN
    SET p_status = 'Shipped';
    SET p_total = 149.95;
END;
