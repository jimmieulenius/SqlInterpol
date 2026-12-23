SET TERM ^ ;
CREATE PROCEDURE get_order_summary(p_id INT)
RETURNS (p_status VARCHAR(50), p_total DECIMAL(18, 2)) AS
BEGIN
    p_status = 'Shipped';
    p_total = 149.95;
END^
SET TERM ; ^
