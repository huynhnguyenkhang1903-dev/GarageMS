/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 03_Triggers.sql
   MỤC ĐÍCH: Trigger đảm bảo toàn vẹn dữ liệu:
             - Cập nhật tồn kho & nhật ký kho tự động.
             - Tích điểm, cập nhật công nợ, doanh số khách hàng.
             - Lịch sử trạng thái phiếu sửa chữa tự động.
             - Bảo vệ xuất kho khi không đủ tồn.
   GHI CHÚ : Trigger đọc người dùng hiện tại qua
             SESSION_CONTEXT(N'UserId') do lớp DAL thiết lập.
   ============================================================= */

USE [GarageMS];
GO

/* -------------------------------------------------------------
   THỦ TỤC TRỢ GIÚP: Cập nhật tồn kho + ghi nhật ký kho.
   Các trigger gọi lại thủ tục này để tránh lặp code.
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.sp_AdjustStock', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AdjustStock;
GO
CREATE PROCEDURE dbo.sp_AdjustStock
    @PartId          INT,
    @WarehouseId     INT,
    @ChangeType      NVARCHAR(20),
    @QuantityChange  DECIMAL(18,2),
    @ReferenceCode   NVARCHAR(50) = NULL,
    @CreatedBy       NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @before DECIMAL(18,2) = 0;
    DECLARE @after  DECIMAL(18,2);

    SELECT @before = Quantity
    FROM dbo.PartStock
    WHERE PartId = @PartId AND WarehouseId = @WarehouseId;

    IF @before IS NULL SET @before = 0;

    SET @after = @before + @QuantityChange;

    -- Không cho phép tồn âm
    IF @after < 0
        THROW 51000, N'Tồn kho không đủ để thực hiện thao tác xuất.', 1;

    IF @QuantityChange <> 0
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.PartStock WHERE PartId = @PartId AND WarehouseId = @WarehouseId)
            UPDATE dbo.PartStock
            SET Quantity = @after
            WHERE PartId = @PartId AND WarehouseId = @WarehouseId;
        ELSE
            INSERT INTO dbo.PartStock (PartId, WarehouseId, Quantity)
            VALUES (@PartId, @WarehouseId, @after);

        INSERT INTO dbo.StockLogs (PartId, WarehouseId, ChangeType, ReferenceCode,
                                   QuantityChange, QuantityBefore, QuantityAfter, CreatedBy)
        VALUES (@PartId, @WarehouseId, @ChangeType, @ReferenceCode,
                @QuantityChange, @before, @after, @CreatedBy);
    END
END
GO

/* =============================================================
   TRIGGER 1: Phiếu NHẬP kho -> tăng tồn + ghi nhật ký (IN)
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_StockInvoiceItems_AfterInsert', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_StockInvoiceItems_AfterInsert;
GO
CREATE TRIGGER dbo.trg_StockInvoiceItems_AfterInsert
ON dbo.StockInvoiceItems
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PartId INT, @Qty DECIMAL(18,2), @Wh INT, @Ref NVARCHAR(50), @By NVARCHAR(50);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.PartId, i.Quantity, s.WarehouseId, s.Code, s.CreatedBy
        FROM inserted i
        JOIN dbo.StockInvoices s ON s.Id = i.StockInvoiceId
        WHERE s.Status = N'COMPLETED';

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC dbo.sp_AdjustStock @PartId, @Wh, N'IN', @Qty, @Ref, @By;
        FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 2: Hủy phiếu NHẬP (xóa dòng) -> giảm tồn + nhật ký
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_StockInvoiceItems_AfterDelete', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_StockInvoiceItems_AfterDelete;
GO
CREATE TRIGGER dbo.trg_StockInvoiceItems_AfterDelete
ON dbo.StockInvoiceItems
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PartId INT, @Qty DECIMAL(18,2), @Wh INT, @Ref NVARCHAR(50), @By NVARCHAR(50);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT d.PartId, d.Quantity, s.WarehouseId, s.Code, s.CancelledBy
        FROM deleted d
        JOIN dbo.StockInvoices s ON s.Id = d.StockInvoiceId;

    DECLARE @NegQty DECIMAL(18,2);

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Xuất ra từ phần tồn đã nhập: giảm tồn, ký hiệu OUT để đối soát
        SET @NegQty = -@Qty;
        EXEC dbo.sp_AdjustStock @PartId, @Wh, N'OUT', @NegQty, @Ref, @By;
        FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 3: Phiếu XUẤT kho -> giảm tồn + nhật ký (OUT)
             (từ chối nếu tồn kho không đủ)
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_StockOutInvoiceItems_AfterInsert', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_StockOutInvoiceItems_AfterInsert;
GO
CREATE TRIGGER dbo.trg_StockOutInvoiceItems_AfterInsert
ON dbo.StockOutInvoiceItems
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Kiểm tra đủ tồn trước khi xuất
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.StockOutInvoices s ON s.Id = i.StockOutInvoiceId
        WHERE s.Status = N'COMPLETED'
          AND EXISTS (
              SELECT 1
              FROM dbo.PartStock ps
              WHERE ps.PartId = i.PartId
                AND ps.WarehouseId = s.WarehouseId
                AND ps.Quantity - i.Quantity < 0
          )
    )
        THROW 51001, N'Xuất kho thất bại: tồn kho không đủ.', 1;

    DECLARE @PartId INT, @Qty DECIMAL(18,2), @Wh INT, @Ref NVARCHAR(50), @By NVARCHAR(50);
    DECLARE @NegQty DECIMAL(18,2);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.PartId, i.Quantity, s.WarehouseId, s.Code, s.CreatedBy
        FROM inserted i
        JOIN dbo.StockOutInvoices s ON s.Id = i.StockOutInvoiceId
        WHERE s.Status = N'COMPLETED';

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @NegQty = -@Qty;
        EXEC dbo.sp_AdjustStock @PartId, @Wh, N'OUT', @NegQty, @Ref, @By;
        FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 4: Hủy phiếu XUẤT (xóa dòng) -> hoàn trả tồn + nhật ký
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_StockOutInvoiceItems_AfterDelete', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_StockOutInvoiceItems_AfterDelete;
GO
CREATE TRIGGER dbo.trg_StockOutInvoiceItems_AfterDelete
ON dbo.StockOutInvoiceItems
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PartId INT, @Qty DECIMAL(18,2), @Wh INT, @Ref NVARCHAR(50), @By NVARCHAR(50);
    DECLARE @NegQty DECIMAL(18,2);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT d.PartId, d.Quantity, s.WarehouseId, s.Code, s.CancelledBy
        FROM deleted d
        JOIN dbo.StockOutInvoices s ON s.Id = d.StockOutInvoiceId;

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @NegQty = -@Qty;
        EXEC dbo.sp_AdjustStock @PartId, @Wh, N'IN', @Qty, @Ref, @By;
        FETCH NEXT FROM cur INTO @PartId, @Qty, @Wh, @Ref, @By;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 5: Điều chỉnh tồn -> cập nhật tồn mới + nhật ký (ADJUST)
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_InventoryAdjustments_AfterInsert', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_InventoryAdjustments_AfterInsert;
GO
CREATE TRIGGER dbo.trg_InventoryAdjustments_AfterInsert
ON dbo.InventoryAdjustments
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PartId INT, @Wh INT, @Old DECIMAL(18,2), @New DECIMAL(18,2), @By NVARCHAR(50);
    DECLARE @Delta DECIMAL(18,2);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT PartId, WarehouseId, OldQuantity, NewQuantity, CreatedBy FROM inserted;

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Wh, @Old, @New, @By;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Delta = @New - @Old;
        EXEC dbo.sp_AdjustStock @PartId, @Wh, N'ADJUST', @Delta, NULL, @By;
        FETCH NEXT FROM cur INTO @PartId, @Wh, @Old, @New, @By;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 6: Kiểm kho - khi ghi nhận số lượng thực tế (Difference
             chuyển từ NULL sang giá trị) -> hiệu chỉnh tồn + nhật ký
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_InventoryCountItems_AfterUpdate', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_InventoryCountItems_AfterUpdate;
GO
CREATE TRIGGER dbo.trg_InventoryCountItems_AfterUpdate
ON dbo.InventoryCountItems
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PartId INT, @Wh INT, @Diff DECIMAL(18,2), @Ref NVARCHAR(50);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.PartId, c.WarehouseId, i.Difference, c.Code
        FROM inserted i
        JOIN dbo.InventoryCounts c ON c.Id = i.InventoryCountId
        WHERE c.Status = N'COMPLETED'
          AND i.Difference IS NOT NULL
          AND (SELECT d.Difference FROM deleted d WHERE d.Id = i.Id) IS NULL;

    OPEN cur;
    FETCH NEXT FROM cur INTO @PartId, @Wh, @Diff, @Ref;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF @Diff <> 0
            EXEC dbo.sp_AdjustStock @PartId, @Wh, N'COUNT_CORRECT', @Diff, @Ref, NULL;
        FETCH NEXT FROM cur INTO @PartId, @Wh, @Diff, @Ref;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 7: Hóa đơn mới -> cập nhật doanh số, điểm, công nợ,
             tự động lên hạng thành viên + ghi sổ công nợ.
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_Invoices_AfterInsert', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Invoices_AfterInsert;
GO
CREATE TRIGGER dbo.trg_Invoices_AfterInsert
ON dbo.Invoices
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted WHERE Status = N'VOID') RETURN;

    -- Doanh số + công nợ + điểm
    DECLARE @Unit DECIMAL(18,2);
    SELECT @Unit = CONVERT(DECIMAL(18,2), ISNULL(
        (SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'PointsPerVnd'), N'1000'));

    UPDATE c
    SET c.TotalSpent = c.TotalSpent + i.TotalAmount,
        c.DebtAmount = c.DebtAmount + i.TotalAmount,
        c.Points     = c.Points + FLOOR(i.TotalAmount / @Unit)
    FROM dbo.Customers c
    JOIN inserted i ON c.Id = i.CustomerId;

    -- Ghi sổ công nợ (nợ tăng)
    INSERT INTO dbo.CustomerDebtTransactions
        (CustomerId, InvoiceId, TransactionDate, Type, DebitAmount, CreditAmount, BalanceAfter, Note, CreatedBy)
    SELECT i.CustomerId, i.Id, i.InvoiceDate, N'INVOICE', i.TotalAmount, 0,
           c.DebtAmount, N'Hóa đơn ' + i.Code, i.CreatedBy
    FROM inserted i
    JOIN dbo.Customers c ON c.Id = i.CustomerId;

    -- Tự động nâng hạng thành viên theo điểm
    UPDATE c
    SET c.MembershipRankId = (
        SELECT TOP 1 r.Id
        FROM dbo.MembershipRanks r
        WHERE r.IsActive = 1 AND r.MinPoints <= c.Points
        ORDER BY r.MinPoints DESC)
    FROM dbo.Customers c
    JOIN inserted i ON c.Id = i.CustomerId
    WHERE c.MembershipRankId IS NULL
       OR c.MembershipRankId <> (
            SELECT TOP 1 r.Id
            FROM dbo.MembershipRanks r
            WHERE r.IsActive = 1 AND r.MinPoints <= c.Points
            ORDER BY r.MinPoints DESC);
END
GO

/* =============================================================
   TRIGGER 8: Hủy hóa đơn (VOID) -> hoàn trả doanh số & công nợ
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_Invoices_AfterUpdate', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Invoices_AfterUpdate;
GO
CREATE TRIGGER dbo.trg_Invoices_AfterUpdate
ON dbo.Invoices
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Status) RETURN;
    IF NOT EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON i.Id = d.Id
                   WHERE i.Status = N'VOID' AND d.Status <> N'VOID') RETURN;

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.CustomerId, i.Id, i.TotalAmount, i.PaidAmount, i.CreatedBy, i.InvoiceDate
        FROM inserted i
        JOIN deleted d ON d.Id = i.Id
        WHERE i.Status = N'VOID' AND d.Status <> N'VOID';

    OPEN cur;
    DECLARE @Cus INT, @Inv INT, @Total DECIMAL(18,2), @Paid DECIMAL(18,2), @By NVARCHAR(50), @Dt DATETIME2(0);
    FETCH NEXT FROM cur INTO @Cus, @Inv, @Total, @Paid, @By, @Dt;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        DECLARE @Remain DECIMAL(18,2) = @Total - @Paid;

        UPDATE dbo.Customers
        SET TotalSpent = TotalSpent - @Total,
            DebtAmount = DebtAmount - @Remain
        WHERE Id = @Cus;

        INSERT INTO dbo.CustomerDebtTransactions
            (CustomerId, InvoiceId, TransactionDate, Type, DebitAmount, CreditAmount, BalanceAfter, Note, CreatedBy)
        SELECT @Cus, @Inv, @Dt, N'ADJUST', 0, @Remain, DebtAmount,
               N'Hủy hóa đơn #' + (SELECT Code FROM dbo.Invoices WHERE Id = @Inv), @By
        FROM dbo.Customers WHERE Id = @Cus;

        FETCH NEXT FROM cur INTO @Cus, @Inv, @Total, @Paid, @By, @Dt;
    END
    CLOSE cur;
    DEALLOCATE cur;
END
GO

/* =============================================================
   TRIGGER 9: Thanh toán mới -> cập nhật trạng thái hóa đơn,
             công nợ khách hàng + ghi sổ công nợ.
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_Payments_AfterInsert', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Payments_AfterInsert;
GO
CREATE TRIGGER dbo.trg_Payments_AfterInsert
ON dbo.Payments
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Invoices inv ON inv.Id = i.InvoiceId
               WHERE inv.Status = N'VOID')
        THROW 51002, N'Không thể thanh toán cho hóa đơn đã bị hủy.', 1;

    -- Cập nhật số tiền đã thanh toán trên hóa đơn
    UPDATE inv
    SET inv.PaidAmount = inv.PaidAmount + i.Amount,
        inv.DebtAmount = inv.TotalAmount - inv.PaidAmount - i.Amount,
        inv.Status     = CASE
                            WHEN inv.TotalAmount - inv.PaidAmount - i.Amount <= 0 THEN N'PAID'
                            WHEN inv.PaidAmount + i.Amount > 0 THEN N'PARTIAL'
                            ELSE N'UNPAID'
                         END
    FROM dbo.Invoices inv
    JOIN inserted i ON inv.Id = i.InvoiceId
    WHERE i.Status = N'SUCCESS';

    -- Cập nhật công nợ khách hàng
    UPDATE c
    SET c.DebtAmount = c.DebtAmount - i.Amount
    FROM dbo.Customers c
    JOIN inserted i ON c.Id = (SELECT CustomerId FROM dbo.Invoices WHERE Id = i.InvoiceId)
    WHERE i.Status = N'SUCCESS';

    -- Ghi sổ công nợ (nợ giảm)
    INSERT INTO dbo.CustomerDebtTransactions
        (CustomerId, InvoiceId, TransactionDate, Type, DebitAmount, CreditAmount, BalanceAfter, Note, CreatedBy)
    SELECT c.Id, i.InvoiceId, i.PaymentDate, N'PAYMENT', 0, i.Amount,
           c.DebtAmount, N'Thu tiền hóa đơn', i.CreatedBy
    FROM inserted i
    JOIN dbo.Invoices inv ON inv.Id = i.InvoiceId
    JOIN dbo.Customers c ON c.Id = inv.CustomerId
    WHERE i.Status = N'SUCCESS';
END
GO

/* =============================================================
   TRIGGER 10: Xóa thanh toán (hủy giao dịch) -> hoàn trả trạng thái
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_Payments_AfterDelete', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Payments_AfterDelete;
GO
CREATE TRIGGER dbo.trg_Payments_AfterDelete
ON dbo.Payments
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE inv
    SET inv.PaidAmount = inv.PaidAmount - d.Amount,
        inv.DebtAmount = inv.TotalAmount - inv.PaidAmount + d.Amount,
        inv.Status     = CASE
                            WHEN inv.TotalAmount - inv.PaidAmount + d.Amount <= 0 THEN N'PAID'
                            WHEN inv.PaidAmount - d.Amount > 0 THEN N'PARTIAL'
                            ELSE N'UNPAID'
                         END
    FROM dbo.Invoices inv
    JOIN deleted d ON inv.Id = d.InvoiceId
    WHERE d.Status = N'SUCCESS';

    UPDATE c
    SET c.DebtAmount = c.DebtAmount + d.Amount
    FROM dbo.Customers c
    JOIN deleted d ON c.Id = (SELECT CustomerId FROM dbo.Invoices WHERE Id = d.InvoiceId)
    WHERE d.Status = N'SUCCESS';
END
GO

/* =============================================================
   TRIGGER 11: Phiếu sửa chữa đổi trạng thái -> ghi lịch sử tự động.
              Người thực hiện lấy từ SESSION_CONTEXT(N'UserId').
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_RepairOrders_AfterUpdate', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_RepairOrders_AfterUpdate;
GO
CREATE TRIGGER dbo.trg_RepairOrders_AfterUpdate
ON dbo.RepairOrders
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Status) RETURN;

    INSERT INTO dbo.RepairOrderStatusHistory (RepairOrderId, FromStatus, ToStatus, ChangedBy, Note)
    SELECT i.Id, d.Status, i.Status,
           TRY_CONVERT(INT, SESSION_CONTEXT(N'UserId')),
           N'Đổi trạng thái từ ' + ISNULL(d.Status, N'') + N' sang ' + ISNULL(i.Status, N'')
    FROM inserted i
    JOIN deleted d ON d.Id = i.Id
    WHERE i.Status <> d.Status;
END
GO

/* =============================================================
   TRIGGER 12: Nhân viên bị kỷ luật (nghỉ việc) -> khóa tài khoản.
   ============================================================= */
IF OBJECT_ID(N'dbo.trg_Employees_AfterUpdate', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Employees_AfterUpdate;
GO
CREATE TRIGGER dbo.trg_Employees_AfterUpdate
ON dbo.Employees
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    -- Khi nhân viên bị chấm dứt hợp đồng, tự khóa tài khoản liên kết
    UPDATE u
    SET u.IsActive = 0, u.IsLocked = 1
    FROM dbo.Users u
    JOIN inserted i ON u.EmployeeId = i.Id
    JOIN deleted d ON d.Id = i.Id
    WHERE i.Status = N'TERMINATED' AND d.Status <> N'TERMINATED';
END
GO

PRINT N'Hoàn tất tạo 12 trigger + thủ tục trợ giúp tồn kho.';
GO
