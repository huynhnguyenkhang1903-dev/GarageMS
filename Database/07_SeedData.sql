/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 07_SeedData.sql
   MỤC ĐÍCH: Dữ liệu khởi tạo: vai trò, quyền, cấu hình,
             dữ liệu mẫu để phần mềm chạy được ngay.
   ============================================================= */

USE [GarageMS];
GO

/* -------------------------------------------------------------
   1. CHUỖI SINH MÃ TỰ ĐỘNG
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Customer')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Customer', N'KH', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Vehicle')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Vehicle', N'XE', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Supplier')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Supplier', N'NCC', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Employee')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Employee', N'NV', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'RepairOrder')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'RepairOrder', N'PSC', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Invoice')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Invoice', N'HD', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Payment')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Payment', N'TT', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'StockIn')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'StockIn', N'PN', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'StockOut')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'StockOut', N'PX', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Adjust')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Adjust', N'DC', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Count')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Count', N'KK', 0, 6);
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Appointment')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Appointment', N'LH', 0, 6);
GO

/* -------------------------------------------------------------
   2. HẠNG THÀNH VIÊN
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.MembershipRanks)
BEGIN
    INSERT INTO dbo.MembershipRanks (Code, Name, MinPoints, DiscountPercent, Description) VALUES
    (N'BRONZE',  N'Đồng',      0,    0, N'Hạng thành viên cơ bản'),
    (N'SILVER',  N'Bạc',       100,  2, N'Giảm 2% chi phí dịch vụ'),
    (N'GOLD',    N'Vàng',      500,  5, N'Giảm 5% chi phí dịch vụ'),
    (N'DIAMOND', N'Kim Cương', 1000, 10, N'Giảm 10% chi phí dịch vụ');
END
GO

/* -------------------------------------------------------------
   3. PHƯƠNG THỨC THANH TOÁN
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PaymentMethods)
BEGIN
    INSERT INTO dbo.PaymentMethods (Code, Name, IsActive) VALUES
    (N'CASH',     N'Tiền mặt',      1),
    (N'TRANSFER', N'Chuyển khoản',  1),
    (N'QR',       N'QR Banking',    1),
    (N'CARD',     N'Thẻ',           1);
END
GO

/* -------------------------------------------------------------
   4. ĐƠN VỊ TÍNH
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Units)
BEGIN
    INSERT INTO dbo.Units (Code, Name, IsActive) VALUES
    (N'UNIT',   N'Cái',  1),
    (N'SET',    N'Bộ',   1),
    (N'LITER',  N'Lít',  1),
    (N'KG',     N'Kg',   1),
    (N'BOX',    N'Hộp',  1),
    (N'CAN',    N'Can',  1);
END
GO

/* -------------------------------------------------------------
   5. NHÓM DỊCH VỤ VÀ DỊCH VỤ MẪU
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ServiceCategories)
BEGIN
    INSERT INTO dbo.ServiceCategories (Code, Name, Description) VALUES
    (N'MAINT', N'Bảo dưỡng',   N'Bảo dưỡng định kỳ'),
    (N'ENGINE', N'Máy',        N'Sửa chữa động cơ'),
    (N'BODY',  N'Thân vỏ - Sơn', N'Sơn, đồng, thân vỏ'),
    (N'ELECT', N'Điện',        N'Điện ô tô'),
    (N'UNDER', N'Gầm',         N'Gầm, hệ thống treo'),
    (N'AC',    N'Điều hòa',    N'Điều hòa không khí'),
    (N'TIRE',  N'Lốp',         N'Lốp và mâm');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Services)
BEGIN
    INSERT INTO dbo.Services (Code, Name, CategoryId, Price, Cost, DurationMinutes, Description, WarrantyMonths) VALUES
    (N'SV001', N'Thay nhớt động cơ',            (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'MAINT'), 150000, 90000,  30, N'Thay nhớt máy, thay lọc nhớt', 0),
    (N'SV002', N'Bảo dưỡng 10.000 km',          (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'MAINT'), 900000, 500000, 180, N'Bảo dưỡng định kỳ, kiểm tra toàn bộ', 0),
    (N'SV003', N'Kiểm tra & vệ sinh điều hòa',  (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'AC'),    350000, 150000, 90,  N'Vệ sinh giàn lạnh, nạp gas', 3),
    (N'SV004', N'Bảo dưỡng phanh',              (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'UNDER'), 400000, 200000, 60,  N'Vệ sinh, thay má phanh', 0),
    (N'SV005', N'Cân chỉnh thước lái',          (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'UNDER'), 250000, 100000, 45,  N'Cân chỉnh hệ thống lái', 0),
    (N'SV006', N'Chẩn đoán lỗi điện',           (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'ELECT'), 200000, 80000,  60,  N'Dùng máy chẩn đoán kiểm tra lỗi', 0),
    (N'SV007', N'Sơn sửa vết trầy',             (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'BODY'),  800000, 350000, 240, N'Sơn cục bộ, đánh bóng', 12),
    (N'SV008', N'Thay ắc quy',                  (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'ELECT'), 150000, 50000,  30,  N'Thay bình ắc quy mới', 0),
    (N'SV009', N'Vệ sinh kim phun',             (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'ENGINE'), 450000, 200000, 90, N'Vệ sinh bằng máy siêu âm', 0),
    (N'SV010', N'Thay lọc gió động cơ',         (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'ENGINE'), 80000,  40000,  20,  N'Thay lọc gió mới', 0),
    (N'SV011', N'Cân bằng lốp',                 (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'TIRE'),   100000, 40000,  30,  N'Cân bằng 4 bánh', 0),
    (N'SV012', N'Đảo lốp định kỳ',              (SELECT Id FROM dbo.ServiceCategories WHERE Code=N'TIRE'),   120000, 50000,  40,  N'Đảo lốp 4 bánh theo quy cách', 0);
END
GO

/* -------------------------------------------------------------
   6. NHÓM PHỤ TÙNG, NHÀ CUNG CẤP, PHỤ TÙNG MẪU
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PartCategories)
BEGIN
    INSERT INTO dbo.PartCategories (Code, Name, Description) VALUES
    (N'OIL',    N'Nhớt & Dầu',       N'Nhớt máy, dầu phanh, dầu hộp số'),
    (N'FILTER', N'Lọc',              N'Lọc gió, lọc nhớt, lọc nhiên liệu'),
    (N'BRAKE',  N'Phanh',            N'Má phanh, đĩa phanh, dầu phanh'),
    (N'BATTERY',N'Ắc quy',           N'Ắc quy các loại'),
    (N'LIGHT',  N'Bóng đèn',         N'Bóng đèn pha, xi nhan, taplo'),
    (N'TIRE',   N'Lốp & Mâm',        N'Lốp xe, mâm xe'),
    (N'ENGINE', N'Phụ tùng động cơ', N'Bugie, dây curoa, kim phun');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers)
BEGIN
    INSERT INTO dbo.Suppliers (Code, Name, ContactPerson, Phone, Email, Address, TaxCode) VALUES
    (N'NCC001', N'Công ty TNHH Phụ Tùng Minh Phát', N'Nguyễn Minh Phát', N'0901000001', N'info@minhphat.vn', N'123 Đường 3/2, Q10, TP.HCM', N'0301234567'),
    (N'NCC002', N'Tổng Đại Lý Nhớt Castrol Việt Nam', N'Trần Văn An',    N'0902000002', N'sale@castrolvn.com', N'456 Lê Trọng Tấn, Q.Tân Phú, TP.HCM', N'0307654321');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Parts)
BEGIN
    INSERT INTO dbo.Parts (Code, Barcode, Name, CategoryId, UnitId, SupplierId, CostPrice, SalePrice, MinStock, Location, WarrantyMonths) VALUES
    (N'PT001', N'8930012345671', N'Nhớt động cơ Castrol Magnatec 5W30 (4L)',  (SELECT Id FROM dbo.PartCategories WHERE Code=N'OIL'),     (SELECT Id FROM dbo.Units WHERE Code=N'CAN'),    (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC002'), 550000, 680000, 10, N'K1-A01', 12),
    (N'PT002', N'8930012345672', N'Lọc nhớt Toyota 90915-YZZD1',             (SELECT Id FROM dbo.PartCategories WHERE Code=N'FILTER'), (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC001'), 45000,  80000,  20, N'K1-B02', 6),
    (N'PT003', N'8930012345673', N'Lọc gió động cơ Honda 17220-RNA-A01',     (SELECT Id FROM dbo.PartCategories WHERE Code=N'FILTER'), (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC001'), 120000, 180000, 15, N'K1-B03', 6),
    (N'PT004', N'8930012345674', N'Má phanh trước Hyundai 58101-0UA00',      (SELECT Id FROM dbo.PartCategories WHERE Code=N'BRAKE'),  (SELECT Id FROM dbo.Units WHERE Code=N'SET'),    (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC001'), 350000, 520000, 8,  N'K2-A01', 6),
    (N'PT005', N'8930012345675', N'Ắc quy GS GTX14-BS',                      (SELECT Id FROM dbo.PartCategories WHERE Code=N'BATTERY'), (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC001'), 850000, 1100000, 5, N'K3-A01', 6),
    (N'PT006', N'8930012345676', N'Bóng đèn pha H4 12V 60/55W',              (SELECT Id FROM dbo.PartCategories WHERE Code=N'LIGHT'),  (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC002'), 50000,  90000,  30, N'K3-B01', 3),
    (N'PT007', N'8930012345677', N'Lốp xe Michelin Primacy 4 205/55R16',     (SELECT Id FROM dbo.PartCategories WHERE Code=N'TIRE'),   (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC002'), 1850000, 2250000, 4, N'K4-A01', 24),
    (N'PT008', N'8930012345678', N'Bugie Iridium NGK BKR6EIX-11',            (SELECT Id FROM dbo.PartCategories WHERE Code=N'ENGINE'), (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC001'), 95000,  150000, 24, N'K4-B01', 12),
    (N'PT009', N'8930012345679', N'Dầu phanh DOT4 500ml',                    (SELECT Id FROM dbo.PartCategories WHERE Code=N'BRAKE'),  (SELECT Id FROM dbo.Units WHERE Code=N'UNIT'),   (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC002'), 45000,  75000,  15, N'K2-B02', 6),
    (N'PT010', N'8930012345680', N'Cần gạt nước Bosch 650mm (cặp)',          (SELECT Id FROM dbo.PartCategories WHERE Code=N'ENGINE'), (SELECT Id FROM dbo.Units WHERE Code=N'SET'),    (SELECT Id FROM dbo.Suppliers WHERE Code=N'NCC002'), 180000, 280000, 12, N'K4-B02', 3);
END
GO

/* -------------------------------------------------------------
   7. HÃNG XE VÀ DÒNG XE
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.VehicleBrands)
BEGIN
    INSERT INTO dbo.VehicleBrands (Code, Name, Country) VALUES
    (N'TOYOTA',  N'Toyota',  N'Nhật Bản'),
    (N'HONDA',   N'Honda',   N'Nhật Bản'),
    (N'HYUNDAI', N'Hyundai', N'Hàn Quốc'),
    (N'KIA',     N'Kia',     N'Hàn Quốc'),
    (N'FORD',    N'Ford',    N'Mỹ'),
    (N'MAZDA',   N'Mazda',   N'Nhật Bản'),
    (N'MITS',    N'Mitsubishi', N'Nhật Bản'),
    (N'NISSAN',  N'Nissan',  N'Nhật Bản'),
    (N'VINFAST', N'VinFast', N'Việt Nam'),
    (N'MERC',    N'Mercedes-Benz', N'Đức');

    INSERT INTO dbo.VehicleModels (Code, Name, BrandId, BodyType) VALUES
    (N'M001', N'Vios',       (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'TOYOTA'),  N'Sedan'),
    (N'M002', N'Camry',      (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'TOYOTA'),  N'Sedan'),
    (N'M003', N'Fortuner',   (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'TOYOTA'),  N'SUV'),
    (N'M004', N'City',       (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'HONDA'),   N'Sedan'),
    (N'M005', N'CR-V',       (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'HONDA'),   N'SUV'),
    (N'M006', N'Accent',     (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'HYUNDAI'), N'Sedan'),
    (N'M007', N'Santa Fe',   (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'HYUNDAI'), N'SUV'),
    (N'M008', N'Morning',    (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'KIA'),     N'Hatchback'),
    (N'M009', N'Ranger',     (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'FORD'),    N'Bán tải'),
    (N'M010', N'CX-5',       (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'MAZDA'),   N'SUV'),
    (N'M011', N'Xpander',    (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'MITS'),    N'MPV'),
    (N'M012', N'VF8',        (SELECT Id FROM dbo.VehicleBrands WHERE Code=N'VINFAST'), N'SUV');
END
GO

/* -------------------------------------------------------------
   8. KHO
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Warehouses)
BEGIN
    INSERT INTO dbo.Warehouses (Code, Name, Address) VALUES
    (N'KHO001', N'Kho chính', N'Gara MS - 123 Nguyễn Văn Linh, TP.HCM'),
    (N'KHO002', N'Kho phụ tùng thay thế', N'Chi nhánh 2 - Quận 9, TP.HCM');
END
GO

-- Cấp tồn kho ban đầu cho phụ tùng
IF NOT EXISTS (SELECT 1 FROM dbo.PartStock)
BEGIN
    INSERT INTO dbo.PartStock (PartId, WarehouseId, Quantity)
    SELECT p.Id, (SELECT TOP 1 Id FROM dbo.Warehouses ORDER BY Id), 20 FROM dbo.Parts p;
END
GO

/* -------------------------------------------------------------
   9. PHÒNG BAN, CHỨC DANH, CA LÀM
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Departments)
BEGIN
    INSERT INTO dbo.Departments (Code, Name) VALUES
    (N'DIR',  N'Ban giám đốc'),
    (N'KSX',  N'Kỹ thuật'),
    (N'KD',   N'Kinh doanh - Dịch vụ'),
    (N'HCNS', N'Hành chính - Nhân sự'),
    (N'KT',   N'Kế toán'),
    (N'KHO',  N'Kho');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Positions)
BEGIN
    INSERT INTO dbo.Positions (Code, Name, DepartmentId) VALUES
    (N'GD',  N'Giám đốc',           (SELECT Id FROM dbo.Departments WHERE Code=N'DIR')),
    (N'QL',  N'Quản lý',            (SELECT Id FROM dbo.Departments WHERE Code=N'KD')),
    (N'CVD', N'Cố vấn dịch vụ',     (SELECT Id FROM dbo.Departments WHERE Code=N'KD')),
    (N'KTT', N'Kỹ thuật viên trưởng', (SELECT Id FROM dbo.Departments WHERE Code=N'KSX')),
    (N'KTV', N'Kỹ thuật viên',      (SELECT Id FROM dbo.Departments WHERE Code=N'KSX')),
    (N'TN',  N'Thu ngân',           (SELECT Id FROM dbo.Departments WHERE Code=N'KT')),
    (N'TK',  N'Thủ kho',            (SELECT Id FROM dbo.Departments WHERE Code=N'KHO')),
    (N'KTOAN',N'Kế toán',           (SELECT Id FROM dbo.Departments WHERE Code=N'KT')),
    (N'CSKH',N'Chăm sóc khách hàng',(SELECT Id FROM dbo.Departments WHERE Code=N'KD'));
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Shifts)
BEGIN
    INSERT INTO dbo.Shifts (Code, Name, StartTime, EndTime) VALUES
    (N'CA1', N'Ca sáng',   '07:30', '11:30'),
    (N'CA2', N'Ca chiều',  '13:00', '17:30'),
    (N'CA3', N'Ca tối',    '17:30', '21:30'),
    (N'HC',  N'Hành chính', '08:00', '17:00');
END
GO

/* -------------------------------------------------------------
   10. NHÂN VIÊN MẪU
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Employees)
BEGIN
    INSERT INTO dbo.Employees (Code, FullName, Gender, Birthday, Phone, Email, Address, IdNumber,
                               DepartmentId, PositionId, HireDate, BaseSalary, PayRate, BankAccount, BankName, Status) VALUES
    (N'NV001', N'Phạm Văn Hùng', N'Nam', '1980-01-15', '0911000001', 'hungpv@garagems.vn', N'Q1, TP.HCM', '079080000001',
     (SELECT Id FROM dbo.Departments WHERE Code=N'DIR'), (SELECT Id FROM dbo.Positions WHERE Code=N'GD'), '2015-03-01', 25000000, 1, '12345678901', N'Vietcombank', N'ACTIVE'),
    (N'NV002', N'Lê Thị Mai',   N'Nữ',  '1985-06-20', '0911000002', 'mailt@garagems.vn',   N'Q10, TP.HCM', '079080000002',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KD'),  (SELECT Id FROM dbo.Positions WHERE Code=N'QL'), '2016-07-01', 18000000, 1, '12345678902', N'Vietcombank', N'ACTIVE'),
    (N'NV003', N'Trần Quốc Bảo', N'Nam', '1990-11-05', '0911000003', 'baotq@garagems.vn',  N'Q2, TP.HCM', '079080000003',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KD'),  (SELECT Id FROM dbo.Positions WHERE Code=N'CVD'), '2018-02-15', 12000000, 1, '12345678903', N'BIDV', N'ACTIVE'),
    (N'NV004', N'Nguyễn Văn Đức', N'Nam', '1992-09-10', '0911000004', 'ducnv@garagems.vn',  N'Q3, TP.HCM', '079080000004',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KSX'), (SELECT Id FROM dbo.Positions WHERE Code=N'KTT'), '2017-05-01', 16000000, 1, '12345678904', N'BIDV', N'ACTIVE'),
    (N'NV005', N'Hoàng Minh Tuấn', N'Nam', '1995-03-25', '0911000005', 'tuanhm@garagems.vn', N'Q4, TP.HCM', '079080000005',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KSX'), (SELECT Id FROM dbo.Positions WHERE Code=N'KTV'), '2019-08-01', 10000000, 1, '12345678905', N'Agribank', N'ACTIVE'),
    (N'NV006', N'Đặng Thu Hà', N'Nữ', '1996-12-12', '0911000006', 'had@garagems.vn',      N'Q5, TP.HCM', '079080000006',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KT'),  (SELECT Id FROM dbo.Positions WHERE Code=N'TN'), '2020-01-01', 9000000, 1, '12345678906', N'Agribank', N'ACTIVE'),
    (N'NV007', N'Vũ Đình Nam', N'Nam', '1991-07-08', '0911000007', 'namvd@garagems.vn',    N'Q6, TP.HCM', '079080000007',
     (SELECT Id FROM dbo.Departments WHERE Code=N'KHO'), (SELECT Id FROM dbo.Positions WHERE Code=N'TK'), '2018-09-01', 11000000, 1, '12345678907', N'Techcombank', N'ACTIVE');
END
GO

/* -------------------------------------------------------------
   11. VAI TRÒ
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Roles)
BEGIN
    INSERT INTO dbo.Roles (Code, Name, Description, IsSystem) VALUES
    (N'OWNER',     N'Chủ gara',       N'Toàn quyền hệ thống', 1),
    (N'MANAGER',   N'Quản lý',        N'Quản lý vận hành gara', 0),
    (N'ADVISOR',   N'Cố vấn dịch vụ', N'Tiếp nhận xe, báo giá', 0),
    (N'TECH',      N'Kỹ thuật viên',  N'Thực hiện sửa chữa', 0),
    (N'CASHIER',   N'Thu ngân',       N'Thanh toán, xuất hóa đơn', 0),
    (N'STOCK',     N'Kho',            N'Quản lý nhập xuất tồn kho', 0),
    (N'ACCOUNTANT',N'Kế toán',        N'Kế toán, lương, báo cáo', 0),
    (N'CS',        N'CSKH',           N'Chăm sóc khách hàng', 0),
    (N'CUSTOMER',  N'Khách hàng',     N'Tài khoản khách hàng tự đăng ký', 0);
END
GO

/* -------------------------------------------------------------
   12. QUYỀN (PERMISSIONS)
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions)
BEGIN
    DECLARE @Perm TABLE (Module NVARCHAR(50), Code NVARCHAR(100), Name NVARCHAR(100), Des NVARCHAR(255));
    INSERT INTO @Perm VALUES
    (N'DASHBOARD', N'DASHBOARD_VIEW',   N'Xem Dashboard',              N'Xem trang tổng quan'),
    (N'CUSTOMER',  N'CUSTOMER_VIEW',    N'Xem khách hàng',             N'Xem danh sách khách hàng'),
    (N'CUSTOMER',  N'CUSTOMER_CREATE',  N'Thêm khách hàng',            N'Thêm mới khách hàng'),
    (N'CUSTOMER',  N'CUSTOMER_EDIT',    N'Sửa khách hàng',             N'Cập nhật thông tin khách hàng'),
    (N'CUSTOMER',  N'CUSTOMER_DELETE',  N'Xóa khách hàng',             N'Xóa khách hàng'),
    (N'CUSTOMER',  N'CUSTOMER_DEBT',    N'Quản lý công nợ',            N'Xem và thu công nợ khách hàng'),
    (N'VEHICLE',   N'VEHICLE_VIEW',     N'Xem xe',                     N'Xem danh sách xe'),
    (N'VEHICLE',   N'VEHICLE_CREATE',   N'Thêm xe',                    N'Thêm mới xe'),
    (N'VEHICLE',   N'VEHICLE_EDIT',     N'Sửa xe',                     N'Cập nhật thông tin xe'),
    (N'VEHICLE',   N'VEHICLE_DELETE',   N'Xóa xe',                     N'Xóa xe'),
    (N'SERVICE',   N'SERVICE_VIEW',     N'Xem dịch vụ',                N'Xem danh sách dịch vụ'),
    (N'SERVICE',   N'SERVICE_CREATE',   N'Thêm dịch vụ',               N'Thêm mới dịch vụ'),
    (N'SERVICE',   N'SERVICE_EDIT',     N'Sửa dịch vụ',                N'Cập nhật dịch vụ'),
    (N'SERVICE',   N'SERVICE_DELETE',   N'Xóa dịch vụ',                N'Xóa dịch vụ'),
    (N'PART',      N'PART_VIEW',        N'Xem phụ tùng',               N'Xem danh sách phụ tùng'),
    (N'PART',      N'PART_CREATE',      N'Thêm phụ tùng',              N'Thêm mới phụ tùng'),
    (N'PART',      N'PART_EDIT',        N'Sửa phụ tùng',               N'Cập nhật phụ tùng'),
    (N'PART',      N'PART_DELETE',      N'Xóa phụ tùng',               N'Xóa phụ tùng'),
    (N'PART',      N'PART_BARCODE',     N'In barcode',                 N'In mã vạch, QR phụ tùng'),
    (N'SUPPLIER',  N'SUPPLIER_VIEW',    N'Xem nhà cung cấp',           N'Xem danh sách nhà cung cấp'),
    (N'SUPPLIER',  N'SUPPLIER_CREATE',  N'Thêm nhà cung cấp',          N'Thêm mới nhà cung cấp'),
    (N'SUPPLIER',  N'SUPPLIER_EDIT',    N'Sửa nhà cung cấp',           N'Cập nhật nhà cung cấp'),
    (N'SUPPLIER',  N'SUPPLIER_DELETE',  N'Xóa nhà cung cấp',           N'Xóa nhà cung cấp'),
    (N'WAREHOUSE', N'WAREHOUSE_VIEW',   N'Xem kho',                    N'Xem danh sách kho'),
    (N'WAREHOUSE', N'WAREHOUSE_EDIT',   N'Quản lý kho',                N'Tạo/sửa kho'),
    (N'WAREHOUSE', N'STOCKIN_CREATE',   N'Lập phiếu nhập',             N'Tạo phiếu nhập kho'),
    (N'WAREHOUSE', N'STOCKIN_CANCEL',   N'Hủy phiếu nhập',             N'Hủy phiếu nhập kho'),
    (N'WAREHOUSE', N'STOCKOUT_CREATE',  N'Lập phiếu xuất',             N'Tạo phiếu xuất kho'),
    (N'WAREHOUSE', N'STOCKOUT_CANCEL',  N'Hủy phiếu xuất',             N'Hủy phiếu xuất kho'),
    (N'WAREHOUSE', N'INVENTORY_VIEW',   N'Xem kiểm kho',               N'Xem phiếu kiểm kho'),
    (N'WAREHOUSE', N'INVENTORY_CREATE', N'Tạo kiểm kho',               N'Tạo phiếu kiểm kho'),
    (N'WAREHOUSE', N'ADJUST_CREATE',    N'Điều chỉnh tồn',             N'Điều chỉnh tồn kho'),
    (N'WAREHOUSE', N'STOCKLOG_VIEW',    N'Xem nhật ký kho',            N'Xem nhật ký nhập xuất tồn'),
    (N'REPAIR',    N'REPAIR_VIEW',      N'Xem phiếu sửa chữa',         N'Xem danh sách phiếu sửa chữa'),
    (N'REPAIR',    N'REPAIR_CREATE',    N'Tiếp nhận xe',               N'Tạo phiếu sửa chữa'),
    (N'REPAIR',    N'REPAIR_DIAGNOSE',  N'Chẩn đoán',                  N'Chẩn đoán, báo giá'),
    (N'REPAIR',    N'REPAIR_APPROVE',   N'Duyệt sửa',                  N'Duyệt báo giá sửa chữa'),
    (N'REPAIR',    N'REPAIR_ASSIGN',    N'Giao việc',                  N'Giao việc cho kỹ thuật viên'),
    (N'REPAIR',    N'REPAIR_PROGRESS',  N'Cập nhật tiến độ',           N'Cập nhật tiến độ sửa chữa'),
    (N'REPAIR',    N'REPAIR_COMPLETE',  N'Hoàn thành',                 N'Hoàn thành và xuất hóa đơn'),
    (N'REPAIR',    N'REPAIR_DELIVER',   N'Giao xe',                    N'Bàn giao xe cho khách'),
    (N'REPAIR',    N'REPAIR_CANCEL',    N'Hủy phiếu',                  N'Hủy phiếu sửa chữa'),
    (N'INVOICE',   N'INVOICE_VIEW',     N'Xem hóa đơn',                N'Xem danh sách hóa đơn'),
    (N'INVOICE',   N'INVOICE_PRINT',    N'In hóa đơn',                 N'In hóa đơn'),
    (N'INVOICE',   N'INVOICE_VOID',     N'Hủy hóa đơn',                N'Hủy hóa đơn'),
    (N'PAYMENT',   N'PAYMENT_VIEW',     N'Xem thanh toán',             N'Xem danh sách thanh toán'),
    (N'PAYMENT',   N'PAYMENT_CREATE',   N'Thu tiền',                   N'Tạo thanh toán'),
    (N'PAYMENT',   N'PAYMENT_REFUND',   N'Hoàn tiền',                  N'Hoàn tiền khách hàng'),
    (N'APPOINTMENT',N'APPOINTMENT_VIEW',N'Xem lịch hẹn',               N'Xem lịch hẹn'),
    (N'APPOINTMENT',N'APPOINTMENT_EDIT',N'Quản lý lịch hẹn',           N'Tạo/sửa/hủy lịch hẹn'),
    (N'EMPLOYEE',  N'EMPLOYEE_VIEW',    N'Xem nhân viên',              N'Xem danh sách nhân viên'),
    (N'EMPLOYEE',  N'EMPLOYEE_CREATE',  N'Thêm nhân viên',             N'Thêm mới nhân viên'),
    (N'EMPLOYEE',  N'EMPLOYEE_EDIT',    N'Sửa nhân viên',              N'Cập nhật nhân viên'),
    (N'EMPLOYEE',  N'EMPLOYEE_DELETE',  N'Xóa nhân viên',              N'Xóa nhân viên'),
    (N'ATTENDANCE',N'ATTENDANCE_VIEW',  N'Xem chấm công',              N'Xem chấm công'),
    (N'ATTENDANCE',N'ATTENDANCE_CREATE',N'Chấm công',                  N'Ghi chấm công'),
    (N'SALARY',    N'SALARY_VIEW',      N'Xem lương',                  N'Xem bảng lương'),
    (N'SALARY',    N'SALARY_CALC',      N'Tính lương',                 N'Tính lương hàng loạt'),
    (N'SALARY',    N'SALARY_PAY',       N'Chi trả lương',              N'Xác nhận chi lương'),
    (N'REPORT',    N'REPORT_VIEW',      N'Xem báo cáo',                N'Xem báo cáo doanh thu, lợi nhuận...'),
    (N'REPORT',    N'REPORT_EXPORT',    N'Xuất Excel/PDF',             N'Xuất báo cáo ra file'),
    (N'STATISTIC', N'STATISTIC_VIEW',   N'Xem thống kê',               N'Xem thống kê top'),
    (N'USER',      N'USER_VIEW',        N'Xem tài khoản',              N'Xem danh sách tài khoản'),
    (N'USER',      N'USER_CREATE',      N'Tạo tài khoản',              N'Tạo tài khoản mới'),
    (N'USER',      N'USER_EDIT',        N'Sửa tài khoản',              N'Sửa tài khoản'),
    (N'USER',      N'USER_LOCK',        N'Khóa/Mở khóa',               N'Khóa, mở khóa tài khoản'),
    (N'ROLE',      N'ROLE_VIEW',        N'Xem vai trò',                N'Xem danh sách vai trò'),
    (N'ROLE',      N'ROLE_EDIT',        N'Phân quyền',                 N'Gán quyền cho vai trò'),
    (N'SETTING',   N'SETTING_VIEW',     N'Xem cấu hình',               N'Xem cấu hình hệ thống'),
    (N'SETTING',   N'SETTING_EDIT',     N'Cấu hình',                   N'Chỉnh cấu hình hệ thống'),
    (N'SETTING',   N'SETTING_EMAIL',    N'Cấu hình email',             N'Cấu hình SMTP gửi email'),
    (N'BACKUP',    N'BACKUP_CREATE',    N'Sao lưu',                    N'Sao lưu cơ sở dữ liệu'),
    (N'BACKUP',    N'BACKUP_RESTORE',   N'Phục hồi',                   N'Phục hồi cơ sở dữ liệu'),
    (N'LOG',       N'LOG_VIEW',         N'Xem nhật ký',                N'Xem nhật ký hệ thống');

    INSERT INTO dbo.Permissions (Module, Code, Name, Description)
    SELECT Module, Code, Name, Des FROM @Perm;
END
GO

-- Vai trò Chủ gara: toàn quyền
IF NOT EXISTS (SELECT 1 FROM dbo.RolePermissions)
BEGIN
    INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
    SELECT r.Id, p.Id
    FROM dbo.Roles r CROSS JOIN dbo.Permissions p
    WHERE r.Code = N'OWNER';
END
GO

-- Vai trò Khách hàng: chỉ xem dữ liệu liên quan đến bản thân (xe, phiếu sửa, hóa đơn, lịch hẹn của chính khách)
IF NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp JOIN dbo.Roles r ON rp.RoleId = r.Id WHERE r.Code = N'CUSTOMER')
BEGIN
    INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
    SELECT r.Id, p.Id
    FROM dbo.Roles r
    JOIN dbo.Permissions p ON p.Code IN (
        N'VEHICLE_VIEW', N'VEHICLE_CREATE', N'VEHICLE_EDIT',
        N'SERVICE_VIEW',
        N'PART_VIEW',
        N'REPAIR_VIEW',
        N'INVOICE_VIEW',
        N'APPOINTMENT_VIEW', N'APPOINTMENT_EDIT'
    )
    WHERE r.Code = N'CUSTOMER';
END
GO

/* -------------------------------------------------------------
   13. TÀI KHOẢN ADMIN MẶC ĐỊNH
       Tên đăng nhập : admin
       Mật khẩu      : Admin@123  (hash BCrypt)
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin')
BEGIN
    INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, Phone, RoleId, EmployeeId, IsActive, IsLocked, MustChangePassword)
    SELECT N'admin',
           N'$2a$11$9iHOHCxe/rZ6vzev.PRuaem07jzyl.bqvV9NONwL8qH9kcPqNWSA2',
           N'Quản trị hệ thống',
           N'admin@garagems.vn',
           N'0900000000',
           r.Id,
           (SELECT Id FROM dbo.Employees WHERE Code = N'NV001'),
           1, 0, 0
    FROM dbo.Roles r WHERE r.Code = N'OWNER';
END
GO

/* -------------------------------------------------------------
   14. KHÁCH HÀNG VÀ XE MẪU
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Customers)
BEGIN
    INSERT INTO dbo.Customers (Code, FullName, Gender, Birthday, Phone, Email, Address, IdNumber, MembershipRankId, Points, TotalSpent, DebtAmount, Note)
    VALUES
    (N'KH000001', N'Nguyễn Văn Tài',    N'Nam',  '1988-04-12', '0903000001', 'tainv@gmail.com',    N'Q7, TP.HCM',  '079088000001', (SELECT Id FROM dbo.MembershipRanks WHERE Code=N'GOLD'),    600,  15000000, 0, N'Khách hàng thân thiết'),
    (N'KH000002', N'Trần Thị Lan',      N'Nữ',   '1990-08-23', '0903000002', 'lantt@gmail.com',    N'Q1, TP.HCM',  '079088000002', (SELECT Id FROM dbo.MembershipRanks WHERE Code=N'SILVER'),  200,  5000000,  1200000, N'Còn nợ hóa đơn bảo dưỡng'),
    (N'KH000003', N'Lê Minh Quân',      N'Nam',  '1995-02-05', '0903000003', 'quanlm@gmail.com',   N'Q2, TP.HCM',  '079088000003', (SELECT Id FROM dbo.MembershipRanks WHERE Code=N'BRONZE'),  50,   800000,  0, NULL),
    (N'KH000004', N'Phạm Hồng Nhung',   N'Nữ',   '1992-11-18', '0903000004', 'nhungph@gmail.com', N'Q9, TP.HCM',  '079088000004', (SELECT Id FROM dbo.MembershipRanks WHERE Code=N'BRONZE'),  80,   1200000,  0, NULL),
    (N'KH000005', N'Võ Hoàng Long',     N'Nam',  '1985-06-30', '0903000005', 'longvh@gmail.com',   N'Q3, TP.HCM',  '079088000005', (SELECT Id FROM dbo.MembershipRanks WHERE Code=N'DIAMOND'), 1500, 45000000, 0, N'Khách VIP');

    INSERT INTO dbo.Vehicles (PlateNumber, VIN, EngineNumber, ModelId, Color, YearManufacture, Mileage, CustomerId, FuelType, Gearbox)
    VALUES
    (N'51A-123.45', N'JTDBE32K603001234', N'1NZ-1234567', (SELECT Id FROM dbo.VehicleModels WHERE Code=N'M001'), N'Bạc',  2019, 58000, 1, N'Xăng', N'AT'),
    (N'51B-678.90', N'JTHBE5D2X50012345', N'2AZ-7654321', (SELECT Id FROM dbo.VehicleModels WHERE Code=N'M002'), N'Đen',  2021, 32000, 1, N'Xăng', N'AT'),
    (N'59A-456.78', N'RL4KB5EC0CH001234', N'L15A-2345678', (SELECT Id FROM dbo.VehicleModels WHERE Code=N'M004'), N'Trắng', 2020, 45000, 2, N'Xăng', N'CVT'),
    (N'51C-321.98', N'KMHWE41KBUA001234', N'G4LA-3456789', (SELECT Id FROM dbo.VehicleModels WHERE Code=N'M006'), N'Xanh', 2018, 72000, 3, N'Xăng', N'AT'),
    (N'60A-987.65', N'MFDA341P2LZ001234', N'PE-12345678', (SELECT Id FROM dbo.VehicleModels WHERE Code=N'M011'), N'Xám',  2022, 21000, 5, N'Xăng', N'AT');

    UPDATE dbo.Sequences SET CurrentValue = (SELECT COUNT(*) FROM dbo.Customers) WHERE SeqName = N'Customer';
    UPDATE dbo.Sequences SET CurrentValue = (SELECT COUNT(*) FROM dbo.Vehicles) WHERE SeqName = N'Vehicle';
END
GO

/* -------------------------------------------------------------
   15. THÔNG TIN GARA
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.GarageInfo)
BEGIN
    INSERT INTO dbo.GarageInfo (Name, Address, Phone, Hotline, Email, TaxCode, Website, Slogan,
                                BankAccount, BankName, BankBranch, InvoiceFooter, RegistrationNo)
    VALUES (N'GARA Ô TÔ GARAGE MS', N'123 Nguyễn Văn Linh, P. Tân Thuận, Q.7, TP.HCM',
            N'(028) 1234 5678', N'1900 1234', N'info@garagems.vn', N'0312345678', N'www.garagems.vn',
            N'Uy tín tạo nên thương hiệu', N'123456789', N'Vietcombank', N'Chi nhánh TP.HCM',
            N'Cảm ơn Quý khách đã sử dụng dịch vụ của GARA MS', N'01N0101234');
END
GO

/* -------------------------------------------------------------
   15. CẤU HÌNH HỆ THỐNG
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.SystemConfigs WHERE ConfigKey = N'CompanyName')
BEGIN
    INSERT INTO dbo.SystemConfigs (ConfigKey, ConfigValue, Description, DataType) VALUES
    (N'CompanyName',        N'GARA Ô TÔ GARAGE MS', N'Tên công ty', N'STRING'),
    (N'InvoiceTaxPercent',  N'0',      N'% thuế VAT mặc định trên hóa đơn', N'DECIMAL'),
    (N'PointsPerVnd',       N'1000',   N'Số tiền để tích 1 điểm khách hàng', N'DECIMAL'),
    (N'MaxLoginAttempts',   N'5',      N'Số lần đăng nhập sai trước khi khóa', N'INT'),
    (N'LockoutMinutes',     N'15',     N'Thời gian khóa tài khoản (phút)', N'INT'),
    (N'OtpExpiryMinutes',   N'10',     N'Thời gian hiệu lực mã OTP (phút)', N'INT'),
    (N'SocialInsuranceRate',N'8',      N'% bảo hiểm xã hội trừ lương', N'DECIMAL'),
    (N'OvertimeRate',       N'1.5',    N'Hệ số lương tăng ca', N'DECIMAL'),
    (N'SmtpHost',           N'smtp.gmail.com', N'SMTP server gửi email', N'STRING'),
    (N'SmtpPort',           N'587',    N'Cổng SMTP', N'INT'),
    (N'SmtpEnableSsl',      N'True',   N'Bật SSL cho SMTP', N'BOOL'),
    (N'SmtpUser',           N'',       N'Email gửi OTP', N'STRING'),
    (N'SmtpPass',           N'',       N'Mật khẩu ứng dụng email gửi OTP', N'STRING'),
    (N'SmsProvider',        N'NOT_IMPLEMENTED', N'Nhà cung cấp SMS (thiết kế sẵn)', N'STRING'),
    (N'DefaultTheme',       N'LIGHT',  N'Chủ đề mặc định: LIGHT/DARK', N'STRING'),
    (N'InvoiceFooter',      N'Cảm ơn Quý khách đã sử dụng dịch vụ!', N'Chân trang hóa đơn', N'STRING');
END
GO

PRINT N'Hoàn tất seed data.';
GO
