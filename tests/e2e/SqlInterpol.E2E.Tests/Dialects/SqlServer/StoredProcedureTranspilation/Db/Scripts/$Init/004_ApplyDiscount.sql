CREATE PROCEDURE apply_discount
    @p_id INT,
    @p_total DECIMAL(18, 2) OUTPUT
AS
BEGIN
    SET @p_total = @p_total - 15.00;
    INSERT INTO proc_log (order_id, status) VALUES (@p_id, N'Discounted');
END
