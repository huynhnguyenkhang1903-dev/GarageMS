/* =============================================================
   GARAGE MS - SMOKE TEST LUỒNG NGHIỆP VỤ CHÍNH
   -------------------------------------------------------------
   FILE : 10_SmokeTest.sql
   ============================================================= */
USE [GarageMS];
GO
SET NOCOUNT ON;
DECLARE @rc NVARCHAR(30), @rid INT, @inv INT, @pay INT;
DECLARE @sv1 INT, @sv2 INT, @pt1 INT, @pt2 INT;

SELECT @sv1 = Id FROM dbo.Services WHERE Code = N'SV001';
SELECT @sv2 = Id FROM dbo.Services WHERE Code = N'SV002';
SELECT @pt1 = Id FROM dbo.Parts WHERE Code = N'PT001';
SELECT @pt2 = Id FROM dbo.Parts WHERE Code = N'PT002';

-- 1. Tiếp nhận xe
EXEC dbo.sp_CreateRepairOrder @CustomerId = 1, @VehicleId = 1, @AdvisorId = 3,
     @Complaint = N'Xe giật khi tăng tốc, cần bảo dưỡng định kỳ',
     @Code = @rc OUTPUT, @RepairOrderId = @rid OUTPUT;
PRINT N'1. Phiếu sửa chữa: ' + @rc + N' (Id=' + CAST(@rid AS NVARCHAR(10)) + N')';

-- 2. Thêm dịch vụ + phụ tùng
EXEC dbo.sp_AddRepairService @rid, @sv1, 1, 150000, 0;
EXEC dbo.sp_AddRepairService @rid, @sv2, 1, 900000, 0;
EXEC dbo.sp_AddRepairPart @rid, @pt1, 1, 550000, 680000, 0, 1;
EXEC dbo.sp_AddRepairPart @rid, @pt2, 1, 45000, 80000, 0, 1;
PRINT N'2. Đã thêm 2 dịch vụ + 2 phụ tùng.';

-- 3. Duyệt + giao việc + sửa chữa
EXEC dbo.sp_UpdateRepairOrderStatus @rid, N'APPROVED', 1;
EXEC dbo.sp_UpdateRepairOrderStatus @rid, N'ASSIGNED', 1;
EXEC dbo.sp_UpdateRepairOrderStatus @rid, N'IN_PROGRESS', 1;
PRINT N'3. Đã duyệt và chuyển trạng thái.';

-- 4. Hoàn thành + tạo hóa đơn
EXEC dbo.sp_CompleteRepairOrder @RepairOrderId = @rid, @UserId = 1, @InvoiceId = @inv OUTPUT;
PRINT N'4. Hoàn thành, hóa đơn Id=' + CAST(@inv AS NVARCHAR(10));

-- 5. Thanh toán
EXEC dbo.sp_AddPayment @InvoiceId = @inv, @PaymentMethodId = 1, @Amount = 1810000,
     @CreatedBy = N'admin', @PaymentId = @pay OUTPUT;
PRINT N'5. Đã thanh toán, PaymentId=' + CAST(@pay AS NVARCHAR(10));

-- Kiểm tra kết quả
SELECT i.Code, i.TotalAmount, i.PaidAmount, i.DebtAmount, i.Status
FROM dbo.Invoices i WHERE i.Id = @inv;
SELECT c.FullName, c.Points, c.TotalSpent, c.DebtAmount
FROM dbo.Customers c WHERE c.Id = 1;
SELECT TOP 3 ChangeType, QuantityChange, QuantityBefore, QuantityAfter
FROM dbo.StockLogs ORDER BY Id DESC;
SELECT TOP 5 * FROM dbo.RepairOrderStatusHistory WHERE RepairOrderId = @rid ORDER BY Id;
PRINT N'=== SMOKE TEST HOÀN TẤT ===';
GO
