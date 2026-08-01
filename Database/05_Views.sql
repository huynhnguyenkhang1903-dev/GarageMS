/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 05_Views.sql
   MỤC ĐÍCH: Các view tổng hợp phục vụ hiển thị, báo cáo, thống kê.
   ============================================================= */

USE [GarageMS];
GO

/* Khách hàng kèm hạng thành viên */
IF OBJECT_ID(N'dbo.vw_Customers', N'V') IS NOT NULL DROP VIEW dbo.vw_Customers;
GO
CREATE VIEW dbo.vw_Customers
AS
SELECT c.Id, c.Code, c.FullName, c.Gender, c.Birthday, dbo.fn_GetAge(c.Birthday) AS Age,
       c.Phone, c.Email, c.Address, c.IdNumber,
       c.MembershipRankId, r.Name AS RankName, r.DiscountPercent AS RankDiscount,
       c.Points, c.TotalSpent, c.DebtAmount, c.Note, c.IsActive,
       c.CreatedAt, c.CreatedBy
FROM dbo.Customers c
LEFT JOIN dbo.MembershipRanks r ON r.Id = c.MembershipRankId;
GO

/* Xe kèm thông tin khách hàng, hãng, dòng xe */
IF OBJECT_ID(N'dbo.vw_Vehicles', N'V') IS NOT NULL DROP VIEW dbo.vw_Vehicles;
GO
CREATE VIEW dbo.vw_Vehicles
AS
SELECT v.Id, v.PlateNumber, v.VIN, v.EngineNumber, v.ChassisNumber,
       v.ModelId, m.Name AS ModelName, b.Id AS BrandId, b.Name AS BrandName,
       v.Color, v.YearManufacture, v.Mileage, v.FuelType, v.Gearbox, v.Note,
       v.CustomerId, c.Code AS CustomerCode, c.FullName AS CustomerName, c.Phone AS CustomerPhone,
       v.IsActive, v.CreatedAt
FROM dbo.Vehicles v
LEFT JOIN dbo.VehicleModels m ON m.Id = v.ModelId
LEFT JOIN dbo.VehicleBrands b ON b.Id = m.BrandId
LEFT JOIN dbo.Customers c ON c.Id = v.CustomerId;
GO

/* Phiếu sửa chữa kèm thông tin liên quan */
IF OBJECT_ID(N'dbo.vw_RepairOrders', N'V') IS NOT NULL DROP VIEW dbo.vw_RepairOrders;
GO
CREATE VIEW dbo.vw_RepairOrders
AS
SELECT ro.Id, ro.Code, ro.Status, ro.ReceivedDate, ro.ReceivedOdometer, ro.FuelLevel,
       ro.Complaint, ro.Diagnosis, ro.EstimatedCost, ro.IsUrgent, ro.DueDate,
       ro.CompletedDate, ro.DeliveredDate, ro.Note, ro.CreatedBy,
       ro.CustomerId, c.Code AS CustomerCode, c.FullName AS CustomerName, c.Phone AS CustomerPhone,
       ro.VehicleId, v.PlateNumber, v.VIN, m.Name AS ModelName, b.Name AS BrandName,
       ro.AdvisorId, e.FullName AS AdvisorName,
       dbo.fn_TotalRepairCost(ro.Id) AS TotalCost
FROM dbo.RepairOrders ro
LEFT JOIN dbo.Customers c ON c.Id = ro.CustomerId
LEFT JOIN dbo.Vehicles v ON v.Id = ro.VehicleId
LEFT JOIN dbo.VehicleModels m ON m.Id = v.ModelId
LEFT JOIN dbo.VehicleBrands b ON b.Id = m.BrandId
LEFT JOIN dbo.Employees e ON e.Id = ro.AdvisorId;
GO

/* Chi tiết phiếu sửa chữa: dịch vụ + phụ tùng */
IF OBJECT_ID(N'dbo.vw_RepairOrderDetails', N'V') IS NOT NULL DROP VIEW dbo.vw_RepairOrderDetails;
GO
CREATE VIEW dbo.vw_RepairOrderDetails
AS
SELECT ro.Id AS RepairOrderId, ro.Code AS RepairOrderCode, N'DỊCH VỤ' AS LineType,
       s.Id AS RefId, s.Name AS ItemName, rs.Quantity, rs.Price,
       rs.Discount, (rs.Price - rs.Discount) * rs.Quantity AS Amount,
       rs.Status AS LineStatus, e.FullName AS Technician
FROM dbo.RepairOrders ro
JOIN dbo.RepairOrderServices rs ON rs.RepairOrderId = ro.Id
JOIN dbo.Services s ON s.Id = rs.ServiceId
LEFT JOIN dbo.Employees e ON e.Id = rs.AssignedToEmployeeId
WHERE rs.Status <> N'CANCELLED'
UNION ALL
SELECT ro.Id, ro.Code, N'PHỤ TÙNG',
       p.Id, p.Name, rp.Quantity, rp.SalePrice,
       rp.Discount, (rp.SalePrice - rp.Discount) * rp.Quantity,
       rp.Status, NULL
FROM dbo.RepairOrders ro
JOIN dbo.RepairOrderParts rp ON rp.RepairOrderId = ro.Id
JOIN dbo.Parts p ON p.Id = rp.PartId
WHERE rp.Status <> N'RETURNED';
GO

/* Hóa đơn kèm thông tin liên quan */
IF OBJECT_ID(N'dbo.vw_Invoices', N'V') IS NOT NULL DROP VIEW dbo.vw_Invoices;
GO
CREATE VIEW dbo.vw_Invoices
AS
SELECT i.Id, i.Code, i.InvoiceDate, i.SubTotal, i.DiscountAmount, i.TaxPercent,
       i.TaxAmount, i.TotalAmount, i.PaidAmount, i.DebtAmount, i.Status, i.Note, i.CreatedBy,
       i.RepairOrderId, ro.Code AS RepairOrderCode,
       i.CustomerId, c.Code AS CustomerCode, c.FullName AS CustomerName, c.Phone AS CustomerPhone,
       i.VehicleId, v.PlateNumber, m.Name AS ModelName, b.Name AS BrandName
FROM dbo.Invoices i
LEFT JOIN dbo.RepairOrders ro ON ro.Id = i.RepairOrderId
LEFT JOIN dbo.Customers c ON c.Id = i.CustomerId
LEFT JOIN dbo.Vehicles v ON v.Id = i.VehicleId
LEFT JOIN dbo.VehicleModels m ON m.Id = v.ModelId
LEFT JOIN dbo.VehicleBrands b ON b.Id = m.BrandId;
GO

/* Chi tiết hóa đơn */
IF OBJECT_ID(N'dbo.vw_InvoiceItems', N'V') IS NOT NULL DROP VIEW dbo.vw_InvoiceItems;
GO
CREATE VIEW dbo.vw_InvoiceItems
AS
SELECT ii.Id, ii.InvoiceId, i.Code AS InvoiceCode, ii.ItemType,
       ii.ServiceId, ii.PartId, ii.Name, ii.Quantity, ii.UnitPrice,
       ii.Discount, ii.Amount, ii.RepairOrderServiceId, ii.RepairOrderPartId
FROM dbo.InvoiceItems ii
JOIN dbo.Invoices i ON i.Id = ii.InvoiceId;
GO

/* Tồn kho theo từng kho */
IF OBJECT_ID(N'dbo.vw_StockOnHand', N'V') IS NOT NULL DROP VIEW dbo.vw_StockOnHand;
GO
CREATE VIEW dbo.vw_StockOnHand
AS
SELECT p.Id AS PartId, p.Code AS PartCode, p.Barcode, p.Name AS PartName,
       pc.Name AS CategoryName, u.Name AS UnitName, sup.Name AS SupplierName,
       p.CostPrice, p.SalePrice, p.MinStock, p.Location,
       w.Id AS WarehouseId, w.Name AS WarehouseName,
       ps.Quantity AS StockOnHand,
       CASE WHEN ps.Quantity <= p.MinStock THEN N'CẢNH BÁO' ELSE N'BÌNH THƯỜNG' END AS StockStatus
FROM dbo.PartStock ps
JOIN dbo.Parts p ON p.Id = ps.PartId
JOIN dbo.Warehouses w ON w.Id = ps.WarehouseId
LEFT JOIN dbo.PartCategories pc ON pc.Id = p.CategoryId
LEFT JOIN dbo.Units u ON u.Id = p.UnitId
LEFT JOIN dbo.Suppliers sup ON sup.Id = p.SupplierId;
GO

/* Cảnh báo tồn kho sắp hết */
IF OBJECT_ID(N'dbo.vw_StockAlert', N'V') IS NOT NULL DROP VIEW dbo.vw_StockAlert;
GO
CREATE VIEW dbo.vw_StockAlert
AS
SELECT p.Id, p.Code, p.Barcode, p.Name, p.MinStock,
       SUM(ISNULL(ps.Quantity, 0)) AS TotalStock,
       CASE WHEN SUM(ISNULL(ps.Quantity, 0)) = 0 THEN N'HẾT HÀNG'
            ELSE N'SẮP HẾT' END AS AlertLevel
FROM dbo.Parts p
LEFT JOIN dbo.PartStock ps ON ps.PartId = p.Id
WHERE p.IsActive = 1 AND p.MinStock > 0
GROUP BY p.Id, p.Code, p.Barcode, p.Name, p.MinStock
HAVING SUM(ISNULL(ps.Quantity, 0)) <= p.MinStock;
GO

/* Lịch sử trạng thái phiếu sửa chữa */
IF OBJECT_ID(N'dbo.vw_RepairOrderHistory', N'V') IS NOT NULL DROP VIEW dbo.vw_RepairOrderHistory;
GO
CREATE VIEW dbo.vw_RepairOrderHistory
AS
SELECT h.Id, h.RepairOrderId, ro.Code AS RepairOrderCode,
       h.FromStatus, h.ToStatus, h.ChangedAt, u.FullName AS ChangedByName, h.Note
FROM dbo.RepairOrderStatusHistory h
JOIN dbo.RepairOrders ro ON ro.Id = h.RepairOrderId
LEFT JOIN dbo.Users u ON u.Id = h.ChangedBy;
GO

/* Nhật ký kho */
IF OBJECT_ID(N'dbo.vw_StockLogs', N'V') IS NOT NULL DROP VIEW dbo.vw_StockLogs;
GO
CREATE VIEW dbo.vw_StockLogs
AS
SELECT l.Id, l.PartId, p.Code AS PartCode, p.Name AS PartName,
       w.Name AS WarehouseName, l.ChangeType, l.ReferenceCode,
       l.QuantityChange, l.QuantityBefore, l.QuantityAfter, l.CreatedAt, l.CreatedBy
FROM dbo.StockLogs l
JOIN dbo.Parts p ON p.Id = l.PartId
JOIN dbo.Warehouses w ON w.Id = l.WarehouseId;
GO

/* Doanh thu theo ngày (30 ngày gần nhất) */
IF OBJECT_ID(N'dbo.vw_RevenueDaily', N'V') IS NOT NULL DROP VIEW dbo.vw_RevenueDaily;
GO
CREATE VIEW dbo.vw_RevenueDaily
AS
SELECT CONVERT(DATE, InvoiceDate) AS Day,
       SUM(TotalAmount) AS Revenue
FROM dbo.Invoices
WHERE Status <> N'VOID'
GROUP BY CONVERT(DATE, InvoiceDate);
GO

/* Doanh thu theo tháng */
IF OBJECT_ID(N'dbo.vw_RevenueMonthly', N'V') IS NOT NULL DROP VIEW dbo.vw_RevenueMonthly;
GO
CREATE VIEW dbo.vw_RevenueMonthly
AS
SELECT YEAR(InvoiceDate) AS [Year], MONTH(InvoiceDate) AS [Month],
       CONVERT(CHAR(7), InvoiceDate, 120) AS Period,
       SUM(TotalAmount) AS Revenue,
       SUM(CASE WHEN InvoiceDate >= DATEADD(MONTH, -1, GETDATE()) THEN TotalAmount ELSE 0 END) AS LastMonthRevenue
FROM dbo.Invoices
WHERE Status <> N'VOID'
GROUP BY YEAR(InvoiceDate), MONTH(InvoiceDate), CONVERT(CHAR(7), InvoiceDate, 120);
GO

/* Doanh thu theo phương thức thanh toán */
IF OBJECT_ID(N'dbo.vw_PaymentSummary', N'V') IS NOT NULL DROP VIEW dbo.vw_PaymentSummary;
GO
CREATE VIEW dbo.vw_PaymentSummary
AS
SELECT pm.Id AS PaymentMethodId, pm.Name AS PaymentMethodName,
       CONVERT(DATE, p.PaymentDate) AS PaymentDate,
       SUM(p.Amount) AS TotalAmount,
       COUNT(p.Id)  AS TotalCount
FROM dbo.Payments p
JOIN dbo.PaymentMethods pm ON pm.Id = p.PaymentMethodId
WHERE p.Status = N'SUCCESS'
GROUP BY pm.Id, pm.Name, CONVERT(DATE, p.PaymentDate);
GO

/* Công nợ khách hàng còn thiếu */
IF OBJECT_ID(N'dbo.vw_CustomerDebt', N'V') IS NOT NULL DROP VIEW dbo.vw_CustomerDebt;
GO
CREATE VIEW dbo.vw_CustomerDebt
AS
SELECT c.Id AS CustomerId, c.Code, c.FullName, c.Phone, c.Email, c.Address,
       r.Name AS RankName, c.DebtAmount,
       DATEDIFF(DAY, ISNULL((SELECT MAX(inv.InvoiceDate) FROM dbo.Invoices inv
                             WHERE inv.CustomerId = c.Id AND inv.Status <> N'VOID'), GETDATE()), GETDATE()) AS DaysSinceLastInvoice
FROM dbo.Customers c
LEFT JOIN dbo.MembershipRanks r ON r.Id = c.MembershipRankId
WHERE c.DebtAmount > 0;
GO

/* Nhân viên kèm phòng ban, chức danh */
IF OBJECT_ID(N'dbo.vw_Employees', N'V') IS NOT NULL DROP VIEW dbo.vw_Employees;
GO
CREATE VIEW dbo.vw_Employees
AS
SELECT e.Id, e.Code, e.FullName, e.Gender, e.Birthday, dbo.fn_GetAge(e.Birthday) AS Age,
       e.Phone, e.Email, e.Address, e.IdNumber,
       e.DepartmentId, d.Name AS DepartmentName,
       e.PositionId, p.Name AS PositionName,
       e.HireDate, e.BaseSalary, e.PayRate, e.BankAccount, e.BankName,
       e.Status, e.Note, e.IsActive
FROM dbo.Employees e
LEFT JOIN dbo.Departments d ON d.Id = e.DepartmentId
LEFT JOIN dbo.Positions p ON p.Id = e.PositionId;
GO

/* Tổng hợp chấm công theo nhân viên + tháng */
IF OBJECT_ID(N'dbo.vw_AttendanceSummary', N'V') IS NOT NULL DROP VIEW dbo.vw_AttendanceSummary;
GO
CREATE VIEW dbo.vw_AttendanceSummary
AS
SELECT e.Id AS EmployeeId, e.Code AS EmployeeCode, e.FullName,
       YEAR(a.AttendanceDate) AS [Year], MONTH(a.AttendanceDate) AS [Month],
       COUNT(*) AS TotalDays,
       SUM(CASE WHEN a.IsAbsent = 1 THEN 1 ELSE 0 END) AS AbsentDays,
       SUM(CASE WHEN a.IsLate = 1 THEN 1 ELSE 0 END) AS LateDays,
       SUM(CASE WHEN a.IsEarlyLeave = 1 THEN 1 ELSE 0 END) AS EarlyLeaveDays,
       SUM(a.WorkHours) AS TotalHours
FROM dbo.Attendances a
JOIN dbo.Employees e ON e.Id = a.EmployeeId
GROUP BY e.Id, e.Code, e.FullName, YEAR(a.AttendanceDate), MONTH(a.AttendanceDate);
GO

/* Lịch sử bảo dưỡng xe (phiếu sửa chữa đã hoàn thành) */
IF OBJECT_ID(N'dbo.vw_VehicleServiceHistory', N'V') IS NOT NULL DROP VIEW dbo.vw_VehicleServiceHistory;
GO
CREATE VIEW dbo.vw_VehicleServiceHistory
AS
SELECT v.Id AS VehicleId, v.PlateNumber, ro.Id AS RepairOrderId, ro.Code AS RepairOrderCode,
       ro.ReceivedDate, ro.Status, ro.Complaint, ro.Diagnosis,
       dbo.fn_TotalRepairCost(ro.Id) AS TotalCost,
       e.FullName AS AdvisorName
FROM dbo.Vehicles v
JOIN dbo.RepairOrders ro ON ro.VehicleId = v.Id
LEFT JOIN dbo.Employees e ON e.Id = ro.AdvisorId
WHERE ro.Status IN (N'COMPLETED', N'DELIVERED');
GO

/* Người dùng + vai trò + quyền (view chuẩn hóa cho phân quyền) */
IF OBJECT_ID(N'dbo.vw_UserRoles', N'V') IS NOT NULL DROP VIEW dbo.vw_UserRoles;
GO
CREATE VIEW dbo.vw_UserRoles
AS
SELECT u.Id, u.Username, u.FullName, u.Email, u.Phone, u.IsActive, u.IsLocked,
       u.MustChangePassword, u.LastLoginAt, u.EmployeeId, u.CustomerId,
       u.RoleId, r.Code AS RoleCode, r.Name AS RoleName
FROM dbo.Users u
JOIN dbo.Roles r ON r.Id = u.RoleId;
GO

/* Thông báo kèm tên người nhận */
IF OBJECT_ID(N'dbo.vw_Notifications', N'V') IS NOT NULL DROP VIEW dbo.vw_Notifications;
GO
CREATE VIEW dbo.vw_Notifications
AS
SELECT n.Id, n.UserId, u.FullName AS UserName, n.Title, n.Content,
       n.NotificationType, n.IsRead, n.ReadAt, n.LinkTo, n.CreatedAt
FROM dbo.Notifications n
LEFT JOIN dbo.Users u ON u.Id = n.UserId;
GO

PRINT N'Hoàn tất tạo 17 view.';
GO
