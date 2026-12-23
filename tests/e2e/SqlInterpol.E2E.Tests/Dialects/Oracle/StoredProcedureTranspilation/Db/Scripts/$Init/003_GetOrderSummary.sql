CREATE OR REPLACE PROCEDURE get_order_summary(
    p_id IN NUMBER,
    p_status OUT VARCHAR2,
    p_total OUT NUMBER)
AS
BEGIN
    p_status := 'Shipped';
    p_total := 149.95;
END;
