CREATE PROCEDURE get_order_summary
    @p_id INT,
    @p_status NVARCHAR(50) OUTPUT,
    @p_total DECIMAL(18, 2) OUTPUT
AS
BEGIN
    SET @p_status = N'Shipped';
    SET @p_total = 149.95;
END
