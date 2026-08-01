/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 04_Functions.sql
   MỤC ĐÍCH: Các hàm (Scalar & Inline Table-valued) tiện ích.
   ============================================================= */

USE [GarageMS];
GO

/* -------------------------------------------------------------
   fn_GetStockOnHand - Tồn kho hiện tại của phụ tùng
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_GetStockOnHand', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_GetStockOnHand;
GO
CREATE FUNCTION dbo.fn_GetStockOnHand
(
    @PartId      INT,
    @WarehouseId INT = NULL
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @result DECIMAL(18,2) = 0;
    SELECT @result = SUM(Quantity)
    FROM dbo.PartStock
    WHERE PartId = @PartId
      AND (@WarehouseId IS NULL OR WarehouseId = @WarehouseId);
    RETURN ISNULL(@result, 0);
END
GO

/* -------------------------------------------------------------
   fn_GetCustomerDebt - Công nợ hiện tại của khách hàng
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_GetCustomerDebt', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_GetCustomerDebt;
GO
CREATE FUNCTION dbo.fn_GetCustomerDebt(@CustomerId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @debt DECIMAL(18,2);
    SELECT @debt = DebtAmount FROM dbo.Customers WHERE Id = @CustomerId;
    RETURN ISNULL(@debt, 0);
END
GO

/* -------------------------------------------------------------
   fn_GetAge - Tính tuổi từ ngày sinh
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_GetAge', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_GetAge;
GO
CREATE FUNCTION dbo.fn_GetAge(@Birthday DATE)
RETURNS INT
AS
BEGIN
    IF @Birthday IS NULL RETURN NULL;
    RETURN DATEDIFF(YEAR, @Birthday, GETDATE())
           - CASE WHEN MONTH(@Birthday) > MONTH(GETDATE())
                   OR (MONTH(@Birthday) = MONTH(GETDATE()) AND DAY(@Birthday) > DAY(GETDATE()))
                  THEN 1 ELSE 0 END;
END
GO

/* -------------------------------------------------------------
   fn_FormatCode - Sinh mã nghiệp vụ dạng PREFIX + số đệm 0
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_FormatCode', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_FormatCode;
GO
CREATE FUNCTION dbo.fn_FormatCode(@Prefix NVARCHAR(10), @Value INT, @MinLength INT)
RETURNS NVARCHAR(30)
AS
BEGIN
    RETURN @Prefix + RIGHT(REPLICATE(N'0', @MinLength) + CAST(@Value AS NVARCHAR(20)), @MinLength);
END
GO

/* -------------------------------------------------------------
   fn_RevenueBetween - Tổng doanh thu trong khoảng thời gian
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_RevenueBetween', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_RevenueBetween;
GO
CREATE FUNCTION dbo.fn_RevenueBetween(@From DATETIME2(0), @To DATETIME2(0))
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @result DECIMAL(18,2) = 0;
    SELECT @result = SUM(TotalAmount)
    FROM dbo.Invoices
    WHERE InvoiceDate >= @From AND InvoiceDate < @To
      AND Status <> N'VOID';
    RETURN ISNULL(@result, 0);
END
GO

/* -------------------------------------------------------------
   fn_TotalRepairCost - Tổng chi phí (dv + pt) của phiếu sửa chữa
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_TotalRepairCost', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_TotalRepairCost;
GO
CREATE FUNCTION dbo.fn_TotalRepairCost(@RepairOrderId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @sv DECIMAL(18,2) = 0, @pt DECIMAL(18,2) = 0;
    SELECT @sv = ISNULL(SUM((Price - Discount) * Quantity), 0)
    FROM dbo.RepairOrderServices
    WHERE RepairOrderId = @RepairOrderId AND Status <> N'CANCELLED';
    SELECT @pt = ISNULL(SUM((SalePrice - Discount) * Quantity), 0)
    FROM dbo.RepairOrderParts
    WHERE RepairOrderId = @RepairOrderId AND Status <> N'RETURNED';
    RETURN @sv + @pt;
END
GO

/* -------------------------------------------------------------
   fn_RankForPoints - Xác định hạng thành viên theo số điểm
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_RankForPoints', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_RankForPoints;
GO
CREATE FUNCTION dbo.fn_RankForPoints(@Points INT)
RETURNS INT
AS
BEGIN
    DECLARE @rank INT;
    SELECT TOP 1 @rank = r.Id
    FROM dbo.MembershipRanks r
    WHERE r.IsActive = 1 AND r.MinPoints <= @Points
    ORDER BY r.MinPoints DESC;
    RETURN @rank;
END
GO

/* -------------------------------------------------------------
   fn_InvoicePaidAmount - Số tiền đã thanh toán của hóa đơn
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_InvoicePaidAmount', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_InvoicePaidAmount;
GO
CREATE FUNCTION dbo.fn_InvoicePaidAmount(@InvoiceId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @paid DECIMAL(18,2);
    SELECT @paid = SUM(Amount) FROM dbo.Payments
    WHERE InvoiceId = @InvoiceId AND Status = N'SUCCESS';
    RETURN ISNULL(@paid, 0);
END
GO

/* -------------------------------------------------------------
   fn_WorkingDays - Số ngày làm việc trong khoảng thời gian
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_WorkingDays', N'FN') IS NOT NULL
    DROP FUNCTION dbo.fn_WorkingDays;
GO
CREATE FUNCTION dbo.fn_WorkingDays(@From DATE, @To DATE)
RETURNS INT
AS
BEGIN
    DECLARE @days INT = 0, @cur DATE = @From;
    WHILE @cur <= @To
    BEGIN
        IF DATEPART(WEEKDAY, @cur) NOT IN (7, 1) -- thứ 7, CN nghỉ
            SET @days = @days + 1;
        SET @cur = DATEADD(DAY, 1, @cur);
    END
    RETURN @days;
END
GO

/* -------------------------------------------------------------
   fn_TableValue_ServiceRevenue - Doanh thu theo dịch vụ (table-valued)
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.fn_ServiceRevenue') IS NOT NULL
    DROP FUNCTION dbo.fn_ServiceRevenue;
GO
CREATE FUNCTION dbo.fn_ServiceRevenue(@From DATETIME2(0), @To DATETIME2(0))
RETURNS TABLE
AS
RETURN
(
    SELECT s.Id, s.Code, s.Name,
           SUM(ii.Quantity)                AS TotalQty,
           SUM(ii.Amount)                  AS Revenue,
           SUM(ii.Amount - (s.Cost * ii.Quantity)) AS Profit
    FROM dbo.InvoiceItems ii
    JOIN dbo.Services s ON s.Id = ii.ServiceId
    JOIN dbo.Invoices inv ON inv.Id = ii.InvoiceId
    WHERE ii.ItemType = N'SERVICE'
      AND inv.InvoiceDate >= @From AND inv.InvoiceDate < @To
      AND inv.Status <> N'VOID'
    GROUP BY s.Id, s.Code, s.Name
);
GO

PRINT N'Hoàn tất tạo 9 hàm.';
GO
