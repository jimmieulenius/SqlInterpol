CREATE OR REPLACE PROCEDURE apply_discount(
    p_id IN NUMBER,
    p_total IN OUT NUMBER)
AS
BEGIN
    p_total := p_total - 15.00;
    INSERT INTO proc_log (order_id, status) VALUES (p_id, 'Discounted');
END;
