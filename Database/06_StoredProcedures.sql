/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 06_StoredProcedures.sql
   MỤC ĐÍCH: Toàn bộ stored procedure: nghiệp vụ, bảo mật,
             dashboard, báo cáo, thống kê, sao lưu.
   ============================================================= */

USE [GarageMS];
GO

/* =============================================================
   0. TABLE TYPE (truyền bảng từ ứng dụng vào stored procedure)
   ============================================================= */
IF TYPE_ID(N'dbo.dtv_StockOutItems') IS NOT NULL DROP TYPE dbo.dtv_StockOutItems;
GO
CREATE TYPE dbo.dtv_StockOutItems AS TABLE
(
    PartId    INT,
    Quantity  DECIMAL(18,2),
    SalePrice DECIMAL(18,2)
);
GO

/* =============================================================
   A. SINH MÃ TỰ ĐỘNG
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_GetNextCode', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetNextCode;
GO
CREATE PROCEDURE dbo.sp_GetNextCode
    @SeqName NVARCHAR(50),
    @Code    NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Prefix NVARCHAR(10), @Val INT, @MinLen INT;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE dbo.Sequences WITH (UPDLOCK, ROWLOCK, HOLDLOCK)
        SET CurrentValue = CurrentValue + 1
        WHERE SeqName = @SeqName;

        SELECT @Prefix = Prefix, @Val = CurrentValue, @MinLen = MinLength
        FROM dbo.Sequences WHERE SeqName = @SeqName;

        IF @Prefix IS NULL
            THROW 51010, N'Chuỗi sinh mã chưa được cấu hình.', 1;

        SET @Code = @Prefix + RIGHT(REPLICATE(N'0', @MinLen) + CAST(@Val AS NVARCHAR(20)), @MinLen);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* =============================================================
   B. NHẬT KÝ HỆ THỐNG VÀ THÔNG BÁO
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_LogSystemLog', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_LogSystemLog;
GO
CREATE PROCEDURE dbo.sp_LogSystemLog
    @UserId     INT            = NULL,
    @Username   NVARCHAR(50)   = NULL,
    @Action     NVARCHAR(100),
    @Module     NVARCHAR(50)   = NULL,
    @TableName  NVARCHAR(100)  = NULL,
    @RecordId   NVARCHAR(50)   = NULL,
    @OldValue   NVARCHAR(MAX)  = NULL,
    @NewValue   NVARCHAR(MAX)  = NULL,
    @IpAddress  NVARCHAR(50)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.SystemLogs (UserId, Username, Action, Module, TableName, RecordId, OldValue, NewValue, IpAddress)
    VALUES (@UserId, @Username, @Action, @Module, @TableName, @RecordId, @OldValue, @NewValue, @IpAddress);
END
GO

IF OBJECT_ID(N'dbo.sp_CreateNotification', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateNotification;
GO
CREATE PROCEDURE dbo.sp_CreateNotification
    @UserId           INT           = NULL,
    @Title            NVARCHAR(200),
    @Content          NVARCHAR(MAX) = NULL,
    @NotificationType NVARCHAR(20)  = N'INFO',
    @LinkTo           NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Notifications (UserId, Title, Content, NotificationType, LinkTo)
    VALUES (@UserId, @Title, @Content, @NotificationType, @LinkTo);
END
GO

IF OBJECT_ID(N'dbo.sp_MarkNotificationRead', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_MarkNotificationRead;
GO
CREATE PROCEDURE dbo.sp_MarkNotificationRead
    @UserId INT,
    @Id     BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL
        UPDATE dbo.Notifications SET IsRead = 1, ReadAt = GETDATE()
        WHERE UserId = @UserId OR UserId IS NULL;
    ELSE
        UPDATE dbo.Notifications SET IsRead = 1, ReadAt = GETDATE()
        WHERE Id = @Id AND (UserId = @UserId OR UserId IS NULL);
END
GO

/* =============================================================
   C. BẢO MẬT - ĐĂNG NHẬP, ĐĂNG KÝ, OTP, MẬT KHẨU, KHÓA/MỞ KHÓA
   ============================================================= */

-- Lấy thông tin người dùng theo tên đăng nhập hoặc email
IF OBJECT_ID(N'dbo.sp_Login_GetUser', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Login_GetUser;
GO
CREATE PROCEDURE dbo.sp_Login_GetUser
    @Identifier NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 u.Id, u.Username, u.PasswordHash, u.FullName, u.Email, u.Phone,
           u.RoleId, r.Name AS RoleName, r.Code AS RoleCode,
           u.EmployeeId, u.CustomerId, u.AvatarPath,
           u.IsActive, u.IsLocked, u.FailedLoginCount, u.LockoutEnd,
           u.MustChangePassword, u.LastLoginAt
    FROM dbo.Users u
    JOIN dbo.Roles r ON r.Id = u.RoleId
    WHERE u.Username = @Identifier OR u.Email = @Identifier;
END
GO

-- Ghi nhận đăng nhập thành công
IF OBJECT_ID(N'dbo.sp_Login_UpdateSuccess', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Login_UpdateSuccess;
GO
CREATE PROCEDURE dbo.sp_Login_UpdateSuccess
    @UserId    INT,
    @Token     NVARCHAR(100),
    @ExpiresAt DATETIME2(0),
    @IpAddress NVARCHAR(50)  = NULL,
    @Device    NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET LastLoginAt = GETDATE(), FailedLoginCount = 0, LockoutEnd = NULL, IsLocked = 0
    WHERE Id = @UserId;

    INSERT INTO dbo.UserSessions (UserId, SessionToken, LoginAt, ExpiresAt, IpAddress, Device)
    VALUES (@UserId, @Token, GETDATE(), @ExpiresAt, @IpAddress, @Device);
END
GO

-- Ghi nhận đăng nhập thất bại, tự khóa khi quá số lần
IF OBJECT_ID(N'dbo.sp_Login_UpdateFailed', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Login_UpdateFailed;
GO
CREATE PROCEDURE dbo.sp_Login_UpdateFailed
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @MaxAttempts INT = 5, @LockMinutes INT = 15;
    SELECT @MaxAttempts = CONVERT(INT, ISNULL((SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'MaxLoginAttempts'), N'5'));
    SELECT @LockMinutes = CONVERT(INT, ISNULL((SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'LockoutMinutes'), N'15'));

    UPDATE dbo.Users
    SET FailedLoginCount = FailedLoginCount + 1,
        LockoutEnd       = CASE WHEN FailedLoginCount + 1 >= @MaxAttempts THEN DATEADD(MINUTE, @LockMinutes, GETDATE()) ELSE LockoutEnd END,
        IsLocked         = CASE WHEN FailedLoginCount + 1 >= @MaxAttempts THEN 1 ELSE IsLocked END
    WHERE Id = @UserId;

    SELECT FailedLoginCount, IsLocked, LockoutEnd
    FROM dbo.Users WHERE Id = @UserId;
END
GO

-- Đăng ký tài khoản mới (kiểm tra trùng lặp)
IF OBJECT_ID(N'dbo.sp_RegisterUser', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_RegisterUser;
GO
CREATE PROCEDURE dbo.sp_RegisterUser
    @Username    NVARCHAR(50),
    @PasswordHash NVARCHAR(100),
    @FullName    NVARCHAR(100),
    @Email       NVARCHAR(100),
    @Phone       NVARCHAR(20) = NULL,
    @RoleCode    NVARCHAR(20) = N'CUSTOMER',
    @CustomerId  INT          = NULL,
    @EmployeeId  INT          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE Username = @Username)
        THROW 51020, N'Tên đăng nhập đã tồn tại.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email)
        THROW 51021, N'Email đã được sử dụng.', 1;
    IF @Phone IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Users WHERE Phone = @Phone)
        THROW 51022, N'Số điện thoại đã được sử dụng.', 1;

    DECLARE @RoleId INT = (SELECT Id FROM dbo.Roles WHERE Code = @RoleCode);
    IF @RoleId IS NULL
        THROW 51023, N'Vai trò không hợp lệ.', 1;

    INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, Phone, RoleId, CustomerId, EmployeeId, IsActive, IsLocked)
    VALUES (@Username, @PasswordHash, @FullName, @Email, @Phone, @RoleId, @CustomerId, @EmployeeId, 1, 0);

    SELECT SCOPE_IDENTITY() AS UserId;
END
GO

-- Lưu mã OTP (hủy các OTP cũ cùng mục đích)
IF OBJECT_ID(N'dbo.sp_SaveOtp', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_SaveOtp;
GO
CREATE PROCEDURE dbo.sp_SaveOtp
    @UserId   INT,
    @Email    NVARCHAR(100),
    @Phone    NVARCHAR(20)  = NULL,
    @OtpCode  NVARCHAR(10),
    @Purpose  NVARCHAR(20),
    @ExpiresInMinutes INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Otps SET IsUsed = 1, UsedAt = GETDATE()
    WHERE Email = @Email AND Purpose = @Purpose AND IsUsed = 0;

    INSERT INTO dbo.Otps (UserId, Email, Phone, OtpCode, Purpose, ExpiresAt)
    VALUES (@UserId, @Email, @Phone, @OtpCode, @Purpose, DATEADD(MINUTE, @ExpiresInMinutes, GETDATE()));
END
GO

-- Xác thực mã OTP (chỉ dùng được 1 lần)
IF OBJECT_ID(N'dbo.sp_VerifyOtp', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_VerifyOtp;
GO
CREATE PROCEDURE dbo.sp_VerifyOtp
    @Email   NVARCHAR(100),
    @OtpCode NVARCHAR(10),
    @Purpose NVARCHAR(20),
    @UserId  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id INT;
    SELECT TOP 1 @Id = Id, @UserId = UserId
    FROM dbo.Otps
    WHERE Email = @Email AND OtpCode = @OtpCode AND Purpose = @Purpose
      AND IsUsed = 0 AND ExpiresAt > GETDATE()
    ORDER BY Id DESC;

    IF @Id IS NULL
    BEGIN
        SET @UserId = NULL;
        RETURN;
    END

    UPDATE dbo.Otps SET IsUsed = 1, UsedAt = GETDATE() WHERE Id = @Id;
END
GO

-- Đổi mật khẩu (có kiểm tra lịch sử + ghi lịch sử)
IF OBJECT_ID(N'dbo.sp_ChangePassword', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ChangePassword;
GO
CREATE PROCEDURE dbo.sp_ChangePassword
    @UserId         INT,
    @NewPasswordHash NVARCHAR(100),
    @CheckHistory   BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    IF @CheckHistory = 1 AND EXISTS (
        SELECT 1 FROM dbo.PasswordHistories h
        WHERE h.UserId = @UserId AND h.PasswordHash = @NewPasswordHash
    )
        THROW 51030, N'Mật khẩu mới trùng với mật khẩu gần đây. Vui lòng chọn mật khẩu khác.', 1;

    INSERT INTO dbo.PasswordHistories (UserId, PasswordHash) VALUES (@UserId, @NewPasswordHash);
    UPDATE dbo.Users
    SET PasswordHash = @NewPasswordHash, MustChangePassword = 0, UpdatedAt = GETDATE()
    WHERE Id = @UserId;
END
GO

-- Khóa / mở khóa tài khoản
IF OBJECT_ID(N'dbo.sp_LockUser', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_LockUser;
GO
CREATE PROCEDURE dbo.sp_LockUser
    @UserId INT,
    @LockMinutes INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET IsLocked = 1,
        LockoutEnd = CASE WHEN @LockMinutes IS NULL THEN LockoutEnd ELSE DATEADD(MINUTE, @LockMinutes, GETDATE()) END,
        UpdatedAt = GETDATE()
    WHERE Id = @UserId;
END
GO

IF OBJECT_ID(N'dbo.sp_UnlockUser', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_UnlockUser;
GO
CREATE PROCEDURE dbo.sp_UnlockUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET IsLocked = 0, LockoutEnd = NULL, FailedLoginCount = 0, UpdatedAt = GETDATE()
    WHERE Id = @UserId;
END
GO

-- Danh sách quyền của người dùng
IF OBJECT_ID(N'dbo.sp_GetPermissionsByUser', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetPermissionsByUser;
GO
CREATE PROCEDURE dbo.sp_GetPermissionsByUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DISTINCT p.Code, p.Name, p.Module
    FROM dbo.Users u
    JOIN dbo.RolePermissions rp ON rp.RoleId = u.RoleId
    JOIN dbo.Permissions p ON p.Id = rp.PermissionId
    WHERE u.Id = @UserId;
END
GO

-- Gán / gỡ quyền cho vai trò
IF OBJECT_ID(N'dbo.sp_SetRolePermission', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_SetRolePermission;
GO
CREATE PROCEDURE dbo.sp_SetRolePermission
    @RoleId       INT,
    @PermissionId INT,
    @Grant        BIT
AS
BEGIN
    SET NOCOUNT ON;
    IF @Grant = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.RolePermissions WHERE RoleId = @RoleId AND PermissionId = @PermissionId)
            INSERT INTO dbo.RolePermissions (RoleId, PermissionId) VALUES (@RoleId, @PermissionId);
    END
    ELSE
    BEGIN
        DELETE FROM dbo.RolePermissions WHERE RoleId = @RoleId AND PermissionId = @PermissionId;
    END
END
GO

/* =============================================================
   D. NGHIỆP VỤ KHO
   ============================================================= */

-- Tạo phiếu nhập kho (transaction toàn phần)
IF OBJECT_ID(N'dbo.sp_CreateStockIn', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateStockIn;
GO
CREATE PROCEDURE dbo.sp_CreateStockIn
    @WarehouseId INT,
    @SupplierId  INT           = NULL,
    @CreatedBy   NVARCHAR(50)  = NULL,
    @Note        NVARCHAR(MAX) = NULL,
    @Code        NVARCHAR(20)  OUTPUT,
    @StockInvoiceId INT        OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.sp_GetNextCode N'StockIn', @Code OUTPUT;
        INSERT INTO dbo.StockInvoices (Code, WarehouseId, SupplierId, Status, Note, CreatedBy, TotalAmount)
        VALUES (@Code, @WarehouseId, @SupplierId, N'COMPLETED', @Note, @CreatedBy, 0);
        SET @StockInvoiceId = SCOPE_IDENTITY();
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Thêm dòng chi tiết phiếu nhập (trigger cập nhật tồn)
IF OBJECT_ID(N'dbo.sp_AddStockInItem', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AddStockInItem;
GO
CREATE PROCEDURE dbo.sp_AddStockInItem
    @StockInvoiceId INT,
    @PartId         INT,
    @Quantity       DECIMAL(18,2),
    @CostPrice      DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.StockInvoices WHERE Id = @StockInvoiceId AND Status = N'COMPLETED')
        THROW 51040, N'Phiếu nhập không hợp lệ hoặc đã bị hủy.', 1;

    INSERT INTO dbo.StockInvoiceItems (StockInvoiceId, PartId, Quantity, CostPrice)
    VALUES (@StockInvoiceId, @PartId, @Quantity, @CostPrice);

    UPDATE dbo.StockInvoices
    SET TotalAmount = TotalAmount + @Quantity * @CostPrice
    WHERE Id = @StockInvoiceId;
END
GO

-- Hủy phiếu nhập (xóa dòng => trigger hoàn trả tồn)
IF OBJECT_ID(N'dbo.sp_CancelStockIn', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CancelStockIn;
GO
CREATE PROCEDURE dbo.sp_CancelStockIn
    @StockInvoiceId INT,
    @CancelledBy    NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DELETE FROM dbo.StockInvoiceItems WHERE StockInvoiceId = @StockInvoiceId;
        UPDATE dbo.StockInvoices
        SET Status = N'CANCELLED', CancelledAt = GETDATE(), CancelledBy = @CancelledBy
        WHERE Id = @StockInvoiceId;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Tạo phiếu xuất kho (transaction toàn phần, kiểm tra tồn)
IF OBJECT_ID(N'dbo.sp_CreateStockOut', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateStockOut;
GO
CREATE PROCEDURE dbo.sp_CreateStockOut
    @WarehouseId      INT,
    @EmployeeId       INT           = NULL,
    @Reason           NVARCHAR(20)  = N'REPAIR',
    @ReferenceCode    NVARCHAR(50)  = NULL,
    @CreatedBy        NVARCHAR(50)  = NULL,
    @Note             NVARCHAR(MAX) = NULL,
    @Items            dbo.dtv_StockOutItems READONLY,
    @Code             NVARCHAR(20)  OUTPUT,
    @StockOutInvoiceId INT          OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        -- Kiểm tra đủ tồn
        IF EXISTS (
            SELECT 1 FROM @Items i
            LEFT JOIN dbo.PartStock ps ON ps.PartId = i.PartId AND ps.WarehouseId = @WarehouseId
            WHERE ps.Id IS NULL OR ps.Quantity < i.Quantity
        )
            THROW 51041, N'Tồn kho không đủ để xuất.', 1;

        EXEC dbo.sp_GetNextCode N'StockOut', @Code OUTPUT;
        INSERT INTO dbo.StockOutInvoices (Code, WarehouseId, EmployeeId, Reason, ReferenceCode, Note, Status, CreatedBy)
        VALUES (@Code, @WarehouseId, @EmployeeId, @Reason, @ReferenceCode, @Note, N'COMPLETED', @CreatedBy);
        SET @StockOutInvoiceId = SCOPE_IDENTITY();

        INSERT INTO dbo.StockOutInvoiceItems (StockOutInvoiceId, PartId, Quantity, SalePrice)
        SELECT @StockOutInvoiceId, PartId, Quantity, SalePrice FROM @Items;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Hủy phiếu xuất (xóa dòng => trigger hoàn trả tồn)
IF OBJECT_ID(N'dbo.sp_CancelStockOut', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CancelStockOut;
GO
CREATE PROCEDURE dbo.sp_CancelStockOut
    @StockOutInvoiceId INT,
    @CancelledBy       NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DELETE FROM dbo.StockOutInvoiceItems WHERE StockOutInvoiceId = @StockOutInvoiceId;
        UPDATE dbo.StockOutInvoices
        SET Status = N'CANCELLED', CancelledAt = GETDATE(), CancelledBy = @CancelledBy
        WHERE Id = @StockOutInvoiceId;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Điều chỉnh tồn kho
IF OBJECT_ID(N'dbo.sp_AdjustInventory', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AdjustInventory;
GO
CREATE PROCEDURE dbo.sp_AdjustInventory
    @WarehouseId INT,
    @PartId      INT,
    @NewQuantity DECIMAL(18,2),
    @Reason      NVARCHAR(255),
    @CreatedBy   NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Old DECIMAL(18,2) = ISNULL((SELECT Quantity FROM dbo.PartStock WHERE PartId = @PartId AND WarehouseId = @WarehouseId), 0);
    DECLARE @Code NVARCHAR(20);

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.sp_GetNextCode N'Adjust', @Code OUTPUT;
        INSERT INTO dbo.InventoryAdjustments (Code, WarehouseId, PartId, Reason, OldQuantity, NewQuantity, CreatedBy)
        VALUES (@Code, @WarehouseId, @PartId, @Reason, @Old, @NewQuantity, @CreatedBy);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Tạo phiếu kiểm kho kèm snapshot tồn
IF OBJECT_ID(N'dbo.sp_CreateInventoryCount', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateInventoryCount;
GO
CREATE PROCEDURE dbo.sp_CreateInventoryCount
    @WarehouseId INT,
    @CreatedBy   NVARCHAR(50)  = NULL,
    @Note        NVARCHAR(MAX) = NULL,
    @Code        NVARCHAR(20)  OUTPUT,
    @CountId     INT           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.sp_GetNextCode N'Count', @Code OUTPUT;
        INSERT INTO dbo.InventoryCounts (Code, WarehouseId, Status, Note, CreatedBy)
        VALUES (@Code, @WarehouseId, N'IN_PROGRESS', @Note, @CreatedBy);
        SET @CountId = SCOPE_IDENTITY();

        INSERT INTO dbo.InventoryCountItems (InventoryCountId, PartId, SystemQuantity)
        SELECT @CountId, p.Id, ISNULL(SUM(ps.Quantity), 0)
        FROM dbo.Parts p
        LEFT JOIN dbo.PartStock ps ON ps.PartId = p.Id AND ps.WarehouseId = @WarehouseId
        WHERE p.IsActive = 1
        GROUP BY p.Id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Ghi nhận số lượng thực tế kiểm kho (không hiệu chỉnh tồn ngay)
IF OBJECT_ID(N'dbo.sp_UpdateCountItem', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_UpdateCountItem;
GO
CREATE PROCEDURE dbo.sp_UpdateCountItem
    @CountItemId    INT,
    @ActualQuantity DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InventoryCountItems
    SET ActualQuantity = @ActualQuantity,
        Difference = @ActualQuantity - SystemQuantity
    WHERE Id = @CountItemId;
END
GO

-- Hoàn tất kiểm kho: ghi nhận toàn bộ chênh lệch (trigger hiệu chỉnh tồn)
IF OBJECT_ID(N'dbo.sp_CompleteInventoryCount', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CompleteInventoryCount;
GO
CREATE PROCEDURE dbo.sp_CompleteInventoryCount
    @CountId    INT,
    @CompletedBy NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        -- Đảm bảo mọi dòng chưa kiểm có Difference = 0 (không hiệu chỉnh)
        UPDATE dbo.InventoryCountItems
        SET ActualQuantity = SystemQuantity, Difference = 0
        WHERE InventoryCountId = @CountId AND Difference IS NULL;

        -- Áp dụng hiệu chỉnh tồn kho theo chênh lệch đã kiểm
        DECLARE @PartId INT, @WhId INT, @Diff DECIMAL(18,2), @Ref NVARCHAR(20);
        DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
            SELECT i.PartId, c.WarehouseId, i.Difference, c.Code
            FROM dbo.InventoryCountItems i
            JOIN dbo.InventoryCounts c ON c.Id = i.InventoryCountId
            WHERE i.InventoryCountId = @CountId
              AND i.Difference IS NOT NULL AND i.Difference <> 0;
        OPEN cur;
        FETCH NEXT FROM cur INTO @PartId, @WhId, @Diff, @Ref;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC dbo.sp_AdjustStock @PartId, @WhId, N'COUNT_CORRECT', @Diff, @Ref, @CompletedBy;
            FETCH NEXT FROM cur INTO @PartId, @WhId, @Diff, @Ref;
        END
        CLOSE cur;
        DEALLOCATE cur;

        UPDATE dbo.InventoryCounts
        SET Status = N'COMPLETED', CompletedAt = GETDATE(), CompletedBy = @CompletedBy
        WHERE Id = @CountId;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* =============================================================
   E. NGHIỆP VỤ PHIẾU SỬA CHỮA
   ============================================================= */

-- Tạo phiếu sửa chữa (header)
IF OBJECT_ID(N'dbo.sp_CreateRepairOrder', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateRepairOrder;
GO
CREATE PROCEDURE dbo.sp_CreateRepairOrder
    @CustomerId      INT,
    @VehicleId       INT,
    @AdvisorId       INT           = NULL,
    @ReceivedOdometer INT          = NULL,
    @FuelLevel       NVARCHAR(20)  = NULL,
    @Complaint       NVARCHAR(MAX) = NULL,
    @IsUrgent        BIT           = 0,
    @Note            NVARCHAR(MAX) = NULL,
    @CreatedBy       NVARCHAR(50)  = NULL,
    @Code            NVARCHAR(20)  OUTPUT,
    @RepairOrderId   INT           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.sp_GetNextCode N'RepairOrder', @Code OUTPUT;
        INSERT INTO dbo.RepairOrders
            (Code, CustomerId, VehicleId, AdvisorId, Status, ReceivedDate,
             ReceivedOdometer, FuelLevel, Complaint, IsUrgent, Note, CreatedBy)
        VALUES
            (@Code, @CustomerId, @VehicleId, @AdvisorId, N'NEW', GETDATE(),
             @ReceivedOdometer, @FuelLevel, @Complaint, @IsUrgent, @Note, @CreatedBy);
        SET @RepairOrderId = SCOPE_IDENTITY();

        INSERT INTO dbo.RepairOrderStatusHistory (RepairOrderId, FromStatus, ToStatus, ChangedBy, Note)
        VALUES (@RepairOrderId, NULL, N'NEW', TRY_CONVERT(INT, SESSION_CONTEXT(N'UserId')), N'Tiếp nhận xe');
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Thêm dịch vụ vào phiếu sửa chữa
IF OBJECT_ID(N'dbo.sp_AddRepairService', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AddRepairService;
GO
CREATE PROCEDURE dbo.sp_AddRepairService
    @RepairOrderId INT,
    @ServiceId     INT,
    @Quantity      INT,
    @Price         DECIMAL(18,2),
    @Discount      DECIMAL(18,2) = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.RepairOrderServices WHERE RepairOrderId = @RepairOrderId AND ServiceId = @ServiceId)
        THROW 51050, N'Dịch vụ này đã có trong phiếu sửa chữa.', 1;
    INSERT INTO dbo.RepairOrderServices (RepairOrderId, ServiceId, Quantity, Price, Discount)
    VALUES (@RepairOrderId, @ServiceId, @Quantity, @Price, @Discount);
END
GO

-- Thêm phụ tùng vào phiếu sửa chữa
IF OBJECT_ID(N'dbo.sp_AddRepairPart', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AddRepairPart;
GO
CREATE PROCEDURE dbo.sp_AddRepairPart
    @RepairOrderId INT,
    @PartId        INT,
    @Quantity      DECIMAL(18,2),
    @CostPrice     DECIMAL(18,2),
    @SalePrice     DECIMAL(18,2),
    @Discount      DECIMAL(18,2) = 0,
    @WarehouseId   INT           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.RepairOrderParts (RepairOrderId, PartId, Quantity, CostPrice, SalePrice, Discount, WarehouseId)
    VALUES (@RepairOrderId, @PartId, @Quantity, @CostPrice, @SalePrice, @Discount, @WarehouseId);
END
GO

-- Cập nhật trạng thái phiếu sửa chữa (trigger ghi lịch sử)
IF OBJECT_ID(N'dbo.sp_UpdateRepairOrderStatus', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_UpdateRepairOrderStatus;
GO
CREATE PROCEDURE dbo.sp_UpdateRepairOrderStatus
    @RepairOrderId INT,
    @NewStatus     NVARCHAR(20),
    @UserId        INT = NULL,
    @Note          NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Old NVARCHAR(20);
    SELECT @Old = Status FROM dbo.RepairOrders WHERE Id = @RepairOrderId;
    IF @Old IS NULL THROW 51051, N'Không tìm thấy phiếu sửa chữa.', 1;
    IF @Old = @NewStatus RETURN;

    BEGIN TRY
        BEGIN TRANSACTION;
        IF @UserId IS NOT NULL
            EXEC sp_set_session_context N'UserId', @UserId;

        UPDATE dbo.RepairOrders
        SET Status = @NewStatus, UpdatedAt = GETDATE(), UpdatedBy = SUSER_NAME(),
            DiagnosisDate  = CASE WHEN @NewStatus IN (N'DIAGNOSED', N'QUOTED', N'APPROVED', N'ASSIGNED', N'IN_PROGRESS', N'COMPLETED', N'DELIVERED') AND DiagnosisDate IS NULL THEN GETDATE() ELSE DiagnosisDate END,
            ApprovedDate   = CASE WHEN @NewStatus = N'APPROVED' AND ApprovedDate IS NULL THEN GETDATE() ELSE ApprovedDate END,
            CompletedDate  = CASE WHEN @NewStatus = N'COMPLETED' THEN GETDATE() ELSE CompletedDate END,
            DeliveredDate  = CASE WHEN @NewStatus = N'DELIVERED' THEN GETDATE() ELSE DeliveredDate END
        WHERE Id = @RepairOrderId;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Hoàn thành phiếu sửa chữa: xuất kho phụ tùng đã dùng + tạo hóa đơn
IF OBJECT_ID(N'dbo.sp_CompleteRepairOrder', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CompleteRepairOrder;
GO
CREATE PROCEDURE dbo.sp_CompleteRepairOrder
    @RepairOrderId INT,
    @UserId        INT = NULL,
    @InvoiceId     INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.RepairOrders WHERE Id = @RepairOrderId AND Status IN (N'IN_PROGRESS', N'ASSIGNED', N'APPROVED', N'QUOTED', N'DIAGNOSED', N'NEW'))
        THROW 51052, N'Phiếu sửa chữa không ở trạng thái cho phép hoàn thành.', 1;

    DECLARE @Cus INT, @Ve INT, @Sub DECIMAL(18,2), @TaxP DECIMAL(5,2);
    SELECT @Cus = CustomerId, @Ve = VehicleId FROM dbo.RepairOrders WHERE Id = @RepairOrderId;
    SELECT @TaxP = CONVERT(DECIMAL(5,2), ISNULL((SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'InvoiceTaxPercent'), N'0'));

    BEGIN TRY
        BEGIN TRANSACTION;
        IF @UserId IS NOT NULL EXEC sp_set_session_context N'UserId', @UserId;

        -- 1. Xuất kho các phụ tùng ở trạng thái NEW -> USED
        DECLARE @PartId INT, @Qty DECIMAL(18,2), @Cost DECIMAL(18,2), @Sale DECIMAL(18,2),
                @Disc DECIMAL(18,2), @Wh INT, @RpId INT, @SoutId INT, @SoutCode NVARCHAR(20);

        DECLARE curPart CURSOR LOCAL FAST_FORWARD FOR
            SELECT Id, PartId, Quantity, CostPrice, SalePrice, Discount, WarehouseId
            FROM dbo.RepairOrderParts
            WHERE RepairOrderId = @RepairOrderId AND Status = N'NEW';

        OPEN curPart;
        FETCH NEXT FROM curPart INTO @RpId, @PartId, @Qty, @Cost, @Sale, @Disc, @Wh;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            UPDATE dbo.RepairOrderParts SET Status = N'USED' WHERE Id = @RpId;
            FETCH NEXT FROM curPart INTO @RpId, @PartId, @Qty, @Cost, @Sale, @Disc, @Wh;
        END
        CLOSE curPart;
        DEALLOCATE curPart;

        -- Tạo phiếu xuất kho tổng cho phụ tùng USED
        IF EXISTS (SELECT 1 FROM dbo.RepairOrderParts WHERE RepairOrderId = @RepairOrderId AND Status = N'USED' AND WarehouseId IS NOT NULL)
        BEGIN
            DECLARE @WhMain INT = (SELECT TOP 1 WarehouseId FROM dbo.RepairOrderParts WHERE RepairOrderId = @RepairOrderId AND Status = N'USED' AND WarehouseId IS NOT NULL);
            DECLARE @ROCode NVARCHAR(20) = (SELECT Code FROM dbo.RepairOrders WHERE Id = @RepairOrderId);

            EXEC dbo.sp_GetNextCode N'StockOut', @SoutCode OUTPUT;
            INSERT INTO dbo.StockOutInvoices (Code, WarehouseId, Reason, ReferenceCode, Status, CreatedBy)
            VALUES (@SoutCode, @WhMain, N'REPAIR', @ROCode, N'COMPLETED', SUSER_NAME());
            SET @SoutId = SCOPE_IDENTITY();

            DECLARE curPart2 CURSOR LOCAL FAST_FORWARD FOR
                SELECT rp.Id, rp.PartId, rp.Quantity, rp.SalePrice
                FROM dbo.RepairOrderParts rp
                WHERE rp.RepairOrderId = @RepairOrderId AND rp.Status = N'USED' AND rp.WarehouseId = @WhMain;

            OPEN curPart2;
            FETCH NEXT FROM curPart2 INTO @RpId, @PartId, @Qty, @Sale;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                INSERT INTO dbo.StockOutInvoiceItems (StockOutInvoiceId, PartId, Quantity, SalePrice)
                VALUES (@SoutId, @PartId, @Qty, @Sale);
                UPDATE dbo.RepairOrderParts SET StockOutItemId = (
                    SELECT TOP 1 Id FROM dbo.StockOutInvoiceItems WHERE StockOutInvoiceId = @SoutId AND PartId = @PartId ORDER BY Id DESC
                ) WHERE Id = @RpId;
                FETCH NEXT FROM curPart2 INTO @RpId, @PartId, @Qty, @Sale;
            END
            CLOSE curPart2;
            DEALLOCATE curPart2;
        END

        -- 2. Tính tổng
        SET @Sub = dbo.fn_TotalRepairCost(@RepairOrderId);

        -- 3. Tạo hóa đơn
        DECLARE @InvCode NVARCHAR(20);
        EXEC dbo.sp_GetNextCode N'Invoice', @InvCode OUTPUT;
        INSERT INTO dbo.Invoices (Code, RepairOrderId, CustomerId, VehicleId, InvoiceDate,
                                  SubTotal, DiscountAmount, TaxPercent, TaxAmount, TotalAmount,
                                  PaidAmount, DebtAmount, Status, CreatedBy)
        VALUES (@InvCode, @RepairOrderId, @Cus, @Ve, GETDATE(),
                @Sub, 0, @TaxP, @Sub * @TaxP / 100, @Sub + (@Sub * @TaxP / 100),
                0, @Sub + (@Sub * @TaxP / 100), N'UNPAID', SUSER_NAME());
        SET @InvoiceId = SCOPE_IDENTITY();

        -- 4. Chi tiết hóa đơn (dịch vụ)
        INSERT INTO dbo.InvoiceItems (InvoiceId, ItemType, ServiceId, PartId, Name, Quantity, UnitPrice, Discount, Amount, RepairOrderServiceId, RepairOrderPartId)
        SELECT @InvoiceId, N'SERVICE', s.Id, NULL, s.Name, rs.Quantity, rs.Price, rs.Discount,
               (rs.Price - rs.Discount) * rs.Quantity, rs.Id, NULL
        FROM dbo.RepairOrderServices rs
        JOIN dbo.Services s ON s.Id = rs.ServiceId
        WHERE rs.RepairOrderId = @RepairOrderId AND rs.Status <> N'CANCELLED';

        -- 5. Chi tiết hóa đơn (phụ tùng)
        INSERT INTO dbo.InvoiceItems (InvoiceId, ItemType, ServiceId, PartId, Name, Quantity, UnitPrice, Discount, Amount, RepairOrderServiceId, RepairOrderPartId)
        SELECT @InvoiceId, N'PART', NULL, p.Id, p.Name, rp.Quantity, rp.SalePrice, rp.Discount,
               (rp.SalePrice - rp.Discount) * rp.Quantity, NULL, rp.Id
        FROM dbo.RepairOrderParts rp
        JOIN dbo.Parts p ON p.Id = rp.PartId
        WHERE rp.RepairOrderId = @RepairOrderId AND rp.Status <> N'RETURNED';

        -- 6. Đổi trạng thái phiếu -> COMPLETED
        EXEC dbo.sp_UpdateRepairOrderStatus @RepairOrderId, N'COMPLETED', @UserId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* =============================================================
   F. NGHIỆP VỤ THANH TOÁN
   ============================================================= */

-- Thu tiền hóa đơn (transaction, trigger cập nhật công nợ)
IF OBJECT_ID(N'dbo.sp_AddPayment', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_AddPayment;
GO
CREATE PROCEDURE dbo.sp_AddPayment
    @InvoiceId       INT,
    @PaymentMethodId INT,
    @Amount          DECIMAL(18,2),
    @Reference       NVARCHAR(100) = NULL,
    @CreatedBy       NVARCHAR(50)  = NULL,
    @Note            NVARCHAR(255) = NULL,
    @PaymentId       INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Code NVARCHAR(20), @Debt DECIMAL(18,2);

    SELECT @Debt = DebtAmount FROM dbo.Invoices WHERE Id = @InvoiceId;
    IF @Debt IS NULL THROW 51060, N'Không tìm thấy hóa đơn.', 1;
    IF @Amount <= 0 THROW 51061, N'Số tiền phải lớn hơn 0.', 1;
    IF @Amount > @Debt THROW 51062, N'Số tiền thanh toán vượt quá số còn nợ.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.sp_GetNextCode N'Payment', @Code OUTPUT;
        INSERT INTO dbo.Payments (Code, InvoiceId, PaymentMethodId, Amount, PaymentDate, Reference, Status, Note, CreatedBy)
        VALUES (@Code, @InvoiceId, @PaymentMethodId, @Amount, GETDATE(), @Reference, N'SUCCESS', @Note, @CreatedBy);
        SET @PaymentId = SCOPE_IDENTITY();
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* =============================================================
   G. NGHIỆP VỤ LƯƠNG
   ============================================================= */

-- Tính lương hàng loạt cho một kỳ
IF OBJECT_ID(N'dbo.sp_CalculateSalary', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_CalculateSalary;
GO
CREATE PROCEDURE dbo.sp_CalculateSalary
    @PeriodId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Start DATE, @End DATE;
    SELECT @Start = StartDate, @End = EndDate FROM dbo.SalaryPeriods WHERE Id = @PeriodId;
    IF @Start IS NULL THROW 51070, N'Kỳ lương không tồn tại.', 1;

    DECLARE @SI DECIMAL(5,2) = 8, @OtRate DECIMAL(5,2) = 1.5;
    SELECT @SI = CONVERT(DECIMAL(5,2), ISNULL((SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'SocialInsuranceRate'), N'8'));
    SELECT @OtRate = CONVERT(DECIMAL(5,2), ISNULL((SELECT ConfigValue FROM dbo.SystemConfigs WHERE ConfigKey = N'OvertimeRate'), N'1.5'));

    DECLARE curEmp CURSOR LOCAL FAST_FORWARD FOR
        SELECT e.Id, e.BaseSalary, e.PayRate FROM dbo.Employees e WHERE e.IsActive = 1 AND e.Status <> N'TERMINATED';

    DECLARE @Emp INT, @Base DECIMAL(18,2), @Rate DECIMAL(5,2),
            @WorkDays INT, @PaidLeave INT, @UnpaidLeave INT,
            @OtHours DECIMAL(5,2), @OtPay DECIMAL(18,2),
            @Bonus DECIMAL(18,2), @Fine DECIMAL(18,2), @Advance DECIMAL(18,2),
            @Hourly DECIMAL(18,2), @Soc DECIMAL(18,2), @Net DECIMAL(18,2);

    OPEN curEmp;
    FETCH NEXT FROM curEmp INTO @Emp, @Base, @Rate;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SELECT @WorkDays = COUNT(*), @PaidLeave = 0, @UnpaidLeave = 0,
               @OtHours = ISNULL(SUM(CASE WHEN WorkHours > 8 THEN WorkHours - 8 ELSE 0 END), 0)
        FROM dbo.Attendances
        WHERE EmployeeId = @Emp AND AttendanceDate BETWEEN @Start AND @End;

        -- Tính nghỉ phép có/không lương qua trạng thái (demo: đơn giản hóa)
        SELECT @PaidLeave = COUNT(*) FROM dbo.Attendances
        WHERE EmployeeId = @Emp AND AttendanceDate BETWEEN @Start AND @End AND IsAbsent = 1 AND Note LIKE N'%P%';

        SET @Bonus = ISNULL((SELECT SUM(Amount) FROM dbo.Bonuses WHERE EmployeeId = @Emp AND (PeriodId = @PeriodId OR (PeriodId IS NULL AND BonusDate BETWEEN @Start AND @End))), 0);
        SET @Fine  = ISNULL((SELECT SUM(Amount) FROM dbo.Fines  WHERE EmployeeId = @Emp AND (PeriodId = @PeriodId OR (PeriodId IS NULL AND FineDate   BETWEEN @Start AND @End))), 0);

        SET @Hourly = @Base / 22 / 8;
        SET @OtPay  = @OtHours * @Hourly * @OtRate;
        SET @Soc    = @Base * @SI / 100;
        SET @Advance = 0;
        SET @Net    = @Base + @OtPay + @Bonus - @Fine - @Soc - @Advance;

        IF EXISTS (SELECT 1 FROM dbo.Salaries WHERE EmployeeId = @Emp AND PeriodId = @PeriodId)
            UPDATE dbo.Salaries
            SET BaseSalary = @Base, WorkDays = @WorkDays, PaidLeaveDays = @PaidLeave, UnpaidLeaveDays = @UnpaidLeave,
                OvertimeHours = @OtHours, OvertimePay = @OtPay, BonusAmount = @Bonus, FineAmount = @Fine,
                SocialInsurance = @Soc, AdvanceAmount = @Advance, NetSalary = @Net
            WHERE EmployeeId = @Emp AND PeriodId = @PeriodId;
        ELSE
            INSERT INTO dbo.Salaries (EmployeeId, PeriodId, BaseSalary, WorkDays, PaidLeaveDays, UnpaidLeaveDays,
                                      OvertimeHours, OvertimePay, BonusAmount, FineAmount, SocialInsurance, AdvanceAmount, NetSalary)
            VALUES (@Emp, @PeriodId, @Base, @WorkDays, @PaidLeave, @UnpaidLeave,
                    @OtHours, @OtPay, @Bonus, @Fine, @Soc, @Advance, @Net);

        FETCH NEXT FROM curEmp INTO @Emp, @Base, @Rate;
    END
    CLOSE curEmp;
    DEALLOCATE curEmp;
END
GO

/* =============================================================
   H. DASHBOARD
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_DashboardStats', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DashboardStats;
GO
CREATE PROCEDURE dbo.sp_DashboardStats
AS
BEGIN
    SET NOCOUNT ON;
    -- Tổng quan
    SELECT
        ISNULL((SELECT SUM(TotalAmount) FROM dbo.Invoices WHERE Status <> N'VOID' AND CONVERT(DATE, InvoiceDate) = CONVERT(DATE, GETDATE())), 0)  AS RevenueToday,
        ISNULL((SELECT SUM(TotalAmount) FROM dbo.Invoices WHERE Status <> N'VOID' AND YEAR(InvoiceDate) = YEAR(GETDATE()) AND MONTH(InvoiceDate) = MONTH(GETDATE())), 0) AS RevenueMonth,
        ISNULL((SELECT SUM(TotalAmount) FROM dbo.Invoices WHERE Status <> N'VOID' AND YEAR(InvoiceDate) = YEAR(GETDATE())), 0) AS RevenueYear,
        (SELECT COUNT(*) FROM dbo.Invoices WHERE Status <> N'VOID' AND CONVERT(DATE, InvoiceDate) = CONVERT(DATE, GETDATE())) AS InvoiceToday,
        (SELECT COUNT(*) FROM dbo.Customers WHERE IsActive = 1) AS TotalCustomers,
        (SELECT COUNT(*) FROM dbo.Vehicles WHERE IsActive = 1) AS TotalVehicles,
        (SELECT COUNT(*) FROM dbo.Services WHERE IsActive = 1) AS TotalServices,
        (SELECT COUNT(*) FROM dbo.Parts WHERE IsActive = 1) AS TotalParts,
        (SELECT COUNT(*) FROM dbo.Employees WHERE IsActive = 1 AND Status <> N'TERMINATED') AS TotalEmployees,
        (SELECT COUNT(*) FROM dbo.RepairOrders WHERE Status IN (N'ASSIGNED', N'IN_PROGRESS')) AS VehiclesInRepair,
        (SELECT COUNT(*) FROM dbo.RepairOrders WHERE Status IN (N'NEW', N'DIAGNOSED', N'QUOTED', N'APPROVED')) AS VehiclesWaiting,
        (SELECT COUNT(*) FROM dbo.RepairOrders WHERE Status = N'COMPLETED') AS VehiclesCompleted,
        (SELECT COUNT(*) FROM dbo.RepairOrders WHERE Status = N'DELIVERED') AS VehiclesDelivered,
        (SELECT COUNT(*) FROM dbo.vw_StockAlert) AS LowStockCount,
        ISNULL((SELECT SUM(DebtAmount) FROM dbo.Customers), 0) AS TotalDebt;

    -- Tổng hóa đơn theo trạng thái
    SELECT Status, COUNT(*) AS Total FROM dbo.Invoices GROUP BY Status;

    -- Xe theo trạng thái phiếu sửa chữa
    SELECT Status, COUNT(*) AS Total FROM dbo.RepairOrders GROUP BY Status;
END
GO

-- Doanh thu N ngày gần nhất
IF OBJECT_ID(N'dbo.sp_RevenueDaily', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_RevenueDaily;
GO
CREATE PROCEDURE dbo.sp_RevenueDaily
    @Days INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    WITH nums AS (SELECT TOP (@Days) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n FROM sys.all_objects)
    SELECT CONVERT(DATE, DATEADD(DAY, -n, GETDATE())) AS [Date],
           ISNULL((SELECT SUM(i.TotalAmount) FROM dbo.Invoices i
                   WHERE CONVERT(DATE, i.InvoiceDate) = CONVERT(DATE, DATEADD(DAY, -n, GETDATE()))
                     AND i.Status <> N'VOID'), 0) AS Revenue
    FROM nums
    ORDER BY [Date];
END
GO

-- Doanh thu theo tháng trong năm
IF OBJECT_ID(N'dbo.sp_RevenueByMonth', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_RevenueByMonth;
GO
CREATE PROCEDURE dbo.sp_RevenueByMonth
    @Year INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Year IS NULL SET @Year = YEAR(GETDATE());
    SELECT MONTH(i.InvoiceDate) AS [Month],
           ISNULL(SUM(i.TotalAmount), 0) AS Revenue,
           ISNULL(SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount END), 0) AS ServiceRevenue,
           ISNULL(SUM(CASE WHEN ii.ItemType = N'PART' THEN ii.Amount END), 0) AS PartRevenue
    FROM dbo.Invoices i
    LEFT JOIN dbo.InvoiceItems ii ON ii.InvoiceId = i.Id
    WHERE YEAR(i.InvoiceDate) = @Year AND i.Status <> N'VOID'
    GROUP BY MONTH(i.InvoiceDate);
END
GO

-- Phân bổ doanh thu theo phương thức thanh toán (Pie Chart)
IF OBJECT_ID(N'dbo.sp_RevenueByPaymentMethod', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_RevenueByPaymentMethod;
GO
CREATE PROCEDURE dbo.sp_RevenueByPaymentMethod
    @From DATETIME2(0) = NULL,
    @To   DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @From IS NULL SET @From = DATEADD(MONTH, -1, GETDATE());
    IF @To IS NULL SET @To = GETDATE();
    SELECT pm.Name AS PaymentMethod, SUM(p.Amount) AS Total
    FROM dbo.Payments p
    JOIN dbo.PaymentMethods pm ON pm.Id = p.PaymentMethodId
    WHERE p.Status = N'SUCCESS' AND p.PaymentDate BETWEEN @From AND @To
    GROUP BY pm.Name;
END
GO

/* =============================================================
   I. THỐNG KÊ - TOP
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_TopCustomers', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TopCustomers;
GO
CREATE PROCEDURE dbo.sp_TopCustomers
    @From DATETIME2(0),
    @To   DATETIME2(0),
    @Top  INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) c.Id, c.Code, c.FullName, c.Phone,
           COUNT(DISTINCT i.Id) AS InvoiceCount,
           SUM(i.TotalAmount) AS Revenue
    FROM dbo.Customers c
    JOIN dbo.Invoices i ON i.CustomerId = c.Id
    WHERE i.InvoiceDate BETWEEN @From AND @To AND i.Status <> N'VOID'
    GROUP BY c.Id, c.Code, c.FullName, c.Phone
    ORDER BY Revenue DESC;
END
GO

IF OBJECT_ID(N'dbo.sp_TopServices', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TopServices;
GO
CREATE PROCEDURE dbo.sp_TopServices
    @From DATETIME2(0),
    @To   DATETIME2(0),
    @Top  INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) s.Id, s.Code, s.Name,
           SUM(ii.Quantity) AS TotalQty,
           SUM(ii.Amount) AS Revenue
    FROM dbo.InvoiceItems ii
    JOIN dbo.Services s ON s.Id = ii.ServiceId
    JOIN dbo.Invoices inv ON inv.Id = ii.InvoiceId
    WHERE ii.ItemType = N'SERVICE' AND inv.InvoiceDate BETWEEN @From AND @To AND inv.Status <> N'VOID'
    GROUP BY s.Id, s.Code, s.Name
    ORDER BY Revenue DESC;
END
GO

IF OBJECT_ID(N'dbo.sp_TopParts', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TopParts;
GO
CREATE PROCEDURE dbo.sp_TopParts
    @From DATETIME2(0),
    @To   DATETIME2(0),
    @Top  INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) p.Id, p.Code, p.Barcode, p.Name,
           SUM(ii.Quantity) AS TotalQty,
           SUM(ii.Amount) AS Revenue
    FROM dbo.InvoiceItems ii
    JOIN dbo.Parts p ON p.Id = ii.PartId
    JOIN dbo.Invoices inv ON inv.Id = ii.InvoiceId
    WHERE ii.ItemType = N'PART' AND inv.InvoiceDate BETWEEN @From AND @To AND inv.Status <> N'VOID'
    GROUP BY p.Id, p.Code, p.Barcode, p.Name
    ORDER BY Revenue DESC;
END
GO

IF OBJECT_ID(N'dbo.sp_TopTechnicians', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TopTechnicians;
GO
CREATE PROCEDURE dbo.sp_TopTechnicians
    @From DATETIME2(0),
    @To   DATETIME2(0),
    @Top  INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) e.Id, e.Code, e.FullName,
           COUNT(DISTINCT a.RepairOrderId) AS RepairOrderCount,
           SUM(CASE WHEN a.Status = N'COMPLETED' THEN 1 ELSE 0 END) AS CompletedCount,
           AVG(a.ProgressPercent) AS AvgProgress
    FROM dbo.Assignments a
    JOIN dbo.Employees e ON e.Id = a.TechnicianId
    WHERE a.StartDate BETWEEN @From AND @To
    GROUP BY e.Id, e.Code, e.FullName
    ORDER BY CompletedCount DESC;
END
GO

/* =============================================================
   J. BÁO CÁO
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_ReportRevenue', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportRevenue;
GO
CREATE PROCEDURE dbo.sp_ReportRevenue
    @From DATETIME2(0),
    @To   DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CONVERT(DATE, i.InvoiceDate) AS [Date], i.Code, c.FullName AS CustomerName,
           v.PlateNumber, i.SubTotal, i.DiscountAmount, i.TaxAmount, i.TotalAmount,
           i.PaidAmount, i.DebtAmount, i.Status, e.FullName AS CreatedBy
    FROM dbo.Invoices i
    LEFT JOIN dbo.Customers c ON c.Id = i.CustomerId
    LEFT JOIN dbo.Vehicles v ON v.Id = i.VehicleId
    LEFT JOIN dbo.Users u ON u.Username = i.CreatedBy
    LEFT JOIN dbo.Employees e ON e.Id = u.EmployeeId
    WHERE i.InvoiceDate BETWEEN @From AND @To AND i.Status <> N'VOID'
    ORDER BY i.InvoiceDate;
END
GO

IF OBJECT_ID(N'dbo.sp_ReportProfit', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportProfit;
GO
CREATE PROCEDURE dbo.sp_ReportProfit
    @From DATETIME2(0),
    @To   DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        ISNULL(SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount ELSE 0 END), 0) AS ServiceRevenue,
        ISNULL(SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount - (s.Cost * ii.Quantity) ELSE 0 END), 0) AS ServiceProfit,
        ISNULL(SUM(CASE WHEN ii.ItemType = N'PART' THEN ii.Amount ELSE 0 END), 0) AS PartRevenue,
        ISNULL(SUM(CASE WHEN ii.ItemType = N'PART' THEN ii.Amount - (p.CostPrice * ii.Quantity) ELSE 0 END), 0) AS PartProfit,
        ISNULL(SUM(ii.Amount), 0) AS TotalRevenue,
        ISNULL(SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount - (s.Cost * ii.Quantity)
                        ELSE ii.Amount - (p.CostPrice * ii.Quantity) END), 0) AS TotalProfit
    FROM dbo.InvoiceItems ii
    JOIN dbo.Invoices inv ON inv.Id = ii.InvoiceId
    LEFT JOIN dbo.Services s ON s.Id = ii.ServiceId
    LEFT JOIN dbo.Parts p ON p.Id = ii.PartId
    WHERE inv.InvoiceDate BETWEEN @From AND @To AND inv.Status <> N'VOID';

    SELECT CONVERT(DATE, inv.InvoiceDate) AS [Date],
           SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount ELSE 0 END) AS ServiceRevenue,
           SUM(CASE WHEN ii.ItemType = N'PART' THEN ii.Amount ELSE 0 END) AS PartRevenue,
           SUM(ii.Amount) AS TotalRevenue,
           SUM(CASE WHEN ii.ItemType = N'SERVICE' THEN ii.Amount - (s.Cost * ii.Quantity)
                    ELSE ii.Amount - (p.CostPrice * ii.Quantity) END) AS TotalProfit
    FROM dbo.InvoiceItems ii
    JOIN dbo.Invoices inv ON inv.Id = ii.InvoiceId
    LEFT JOIN dbo.Services s ON s.Id = ii.ServiceId
    LEFT JOIN dbo.Parts p ON p.Id = ii.PartId
    WHERE inv.InvoiceDate BETWEEN @From AND @To AND inv.Status <> N'VOID'
    GROUP BY CONVERT(DATE, inv.InvoiceDate);
END
GO

IF OBJECT_ID(N'dbo.sp_ReportStock', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportStock;
GO
CREATE PROCEDURE dbo.sp_ReportStock
    @WarehouseId INT = NULL,
    @OnlyLowStock BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.Code, p.Barcode, p.Name, pc.Name AS CategoryName, u.Name AS UnitName,
           sup.Name AS SupplierName, p.CostPrice, p.SalePrice, p.MinStock, p.Location,
           SUM(ISNULL(ps.Quantity, 0)) AS StockOnHand,
           SUM(ISNULL(ps.Quantity, 0) * p.CostPrice) AS InventoryValue
    FROM dbo.Parts p
    LEFT JOIN dbo.PartStock ps ON ps.PartId = p.Id AND (@WarehouseId IS NULL OR ps.WarehouseId = @WarehouseId)
    LEFT JOIN dbo.PartCategories pc ON pc.Id = p.CategoryId
    LEFT JOIN dbo.Units u ON u.Id = p.UnitId
    LEFT JOIN dbo.Suppliers sup ON sup.Id = p.SupplierId
    WHERE p.IsActive = 1
    GROUP BY p.Code, p.Barcode, p.Name, pc.Name, u.Name, sup.Name, p.CostPrice, p.SalePrice, p.MinStock, p.Location
    HAVING (@OnlyLowStock = 0 OR SUM(ISNULL(ps.Quantity, 0)) <= p.MinStock)
    ORDER BY p.Code;
END
GO

IF OBJECT_ID(N'dbo.sp_ReportCustomerDebt', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportCustomerDebt;
GO
CREATE PROCEDURE dbo.sp_ReportCustomerDebt
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.Code, c.FullName, c.Phone, c.Email, c.Address, r.Name AS RankName,
           c.Points, c.DebtAmount,
           DATEDIFF(DAY, ISNULL((SELECT MAX(inv.InvoiceDate) FROM dbo.Invoices inv
                                 WHERE inv.CustomerId = c.Id AND inv.Status <> N'VOID'), GETDATE()), GETDATE()) AS DaysSinceLastInvoice
    FROM dbo.Customers c
    LEFT JOIN dbo.MembershipRanks r ON r.Id = c.MembershipRankId
    WHERE c.DebtAmount > 0
    ORDER BY c.DebtAmount DESC;
END
GO

IF OBJECT_ID(N'dbo.sp_ReportAttendance', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportAttendance;
GO
CREATE PROCEDURE dbo.sp_ReportAttendance
    @From DATE,
    @To   DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.Code AS EmployeeCode, e.FullName, d.Name AS DepartmentName,
           COUNT(*) AS TotalDays,
           SUM(CASE WHEN a.IsAbsent = 1 THEN 1 ELSE 0 END) AS AbsentDays,
           SUM(CASE WHEN a.IsLate = 1 THEN 1 ELSE 0 END) AS LateDays,
           SUM(CASE WHEN a.IsEarlyLeave = 1 THEN 1 ELSE 0 END) AS EarlyLeaveDays,
           SUM(a.WorkHours) AS TotalHours
    FROM dbo.Attendances a
    JOIN dbo.Employees e ON e.Id = a.EmployeeId
    LEFT JOIN dbo.Departments d ON d.Id = e.DepartmentId
    WHERE a.AttendanceDate BETWEEN @From AND @To
    GROUP BY e.Code, e.FullName, d.Name;
END
GO

IF OBJECT_ID(N'dbo.sp_ReportSalary', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReportSalary;
GO
CREATE PROCEDURE dbo.sp_ReportSalary
    @PeriodId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT sp.PeriodName, e.Code AS EmployeeCode, e.FullName, d.Name AS DepartmentName,
           s.BaseSalary, s.WorkDays, s.OvertimeHours, s.OvertimePay, s.Allowance,
           s.BonusAmount, s.FineAmount, s.SocialInsurance, s.AdvanceAmount, s.NetSalary, s.Status
    FROM dbo.Salaries s
    JOIN dbo.SalaryPeriods sp ON sp.Id = s.PeriodId
    JOIN dbo.Employees e ON e.Id = s.EmployeeId
    LEFT JOIN dbo.Departments d ON d.Id = e.DepartmentId
    WHERE @PeriodId IS NULL OR s.PeriodId = @PeriodId;
END
GO

/* =============================================================
   K. SAO LƯU / CẤU HÌNH
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_BackupDatabase', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_BackupDatabase;
GO
CREATE PROCEDURE dbo.sp_BackupDatabase
    @FilePath NVARCHAR(500),
    @BackupType NVARCHAR(20) = N'FULL',
    @CreatedBy  NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Start DATETIME2(0) = GETDATE();
    DECLARE @Sql NVARCHAR(MAX) = N'BACKUP DATABASE [GarageMS] TO DISK = ''' + REPLACE(@FilePath, N'''', N'''''') + N''' WITH ' + CASE WHEN @BackupType = N'DIFF' THEN N'DIFFERENTIAL' ELSE N'FORMAT, INIT' END + N';';

    INSERT INTO dbo.BackupLogs (BackupType, FilePath, DatabaseName, SizeMB, StartedAt, Status, CreatedBy)
    VALUES (@BackupType, @FilePath, N'GarageMS', 0, @Start, N'SUCCESS', @CreatedBy);

    BEGIN TRY
        EXEC (@Sql);
        UPDATE dbo.BackupLogs
        SET FinishedAt = GETDATE(),
            SizeMB = ISNULL(CONVERT(DECIMAL(18,2), (SELECT backup_size/1048576.0 FROM msdb.dbo.backupset WHERE database_name = N'GarageMS' AND backup_start_date >= @Start)), 0)
        WHERE DatabaseName = N'GarageMS' AND StartedAt >= @Start AND Status = N'SUCCESS';
    END TRY
    BEGIN CATCH
        UPDATE dbo.BackupLogs
        SET Status = N'FAILED', Note = ERROR_MESSAGE(), FinishedAt = GETDATE()
        WHERE DatabaseName = N'GarageMS' AND StartedAt >= @Start AND Status = N'SUCCESS';
        THROW;
    END CATCH
END
GO

IF OBJECT_ID(N'dbo.sp_GetConfig', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetConfig;
GO
CREATE PROCEDURE dbo.sp_GetConfig
    @ConfigKey NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ConfigKey, ConfigValue, Description, DataType
    FROM dbo.SystemConfigs
    WHERE @ConfigKey IS NULL OR ConfigKey = @ConfigKey;
END
GO

IF OBJECT_ID(N'dbo.sp_SaveConfig', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_SaveConfig;
GO
CREATE PROCEDURE dbo.sp_SaveConfig
    @ConfigKey   NVARCHAR(100),
    @ConfigValue NVARCHAR(MAX),
    @Description NVARCHAR(255) = NULL,
    @DataType    NVARCHAR(20)  = N'STRING'
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.SystemConfigs WHERE ConfigKey = @ConfigKey)
        UPDATE dbo.SystemConfigs SET ConfigValue = @ConfigValue, Description = ISNULL(@Description, Description) WHERE ConfigKey = @ConfigKey;
    ELSE
        INSERT INTO dbo.SystemConfigs (ConfigKey, ConfigValue, Description, DataType) VALUES (@ConfigKey, @ConfigValue, @Description, @DataType);
END
GO

/* =============================================================
   L. CRUD TỔNG QUÁT (MASTER DATA) - KIỂM TRA TRÙNG LẶP
   ============================================================= */
IF OBJECT_ID(N'dbo.sp_Customer_Save', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_Customer_Save;
GO
CREATE PROCEDURE dbo.sp_Customer_Save
    @Id              INT = NULL,
    @Code            NVARCHAR(20),
    @FullName        NVARCHAR(100),
    @Gender          NVARCHAR(10)  = NULL,
    @Birthday        DATE          = NULL,
    @Phone           NVARCHAR(20),
    @Email           NVARCHAR(100) = NULL,
    @Address         NVARCHAR(255) = NULL,
    @IdNumber        NVARCHAR(20)  = NULL,
    @MembershipRankId INT          = NULL,
    @Note            NVARCHAR(MAX) = NULL,
    @UpdatedBy       NVARCHAR(50)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Customers WHERE Phone = @Phone AND (@Id IS NULL OR Id <> @Id))
        THROW 51080, N'Số điện thoại khách hàng đã tồn tại.', 1;
    IF @IdNumber IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Customers WHERE IdNumber = @IdNumber AND (@Id IS NULL OR Id <> @Id))
        THROW 51081, N'Số CCCD khách hàng đã tồn tại.', 1;

    IF @Id IS NULL
    BEGIN
        INSERT INTO dbo.Customers (Code, FullName, Gender, Birthday, Phone, Email, Address, IdNumber, MembershipRankId, Note, CreatedBy)
        VALUES (@Code, @FullName, @Gender, @Birthday, @Phone, @Email, @Address, @IdNumber, @MembershipRankId, @Note, @UpdatedBy);
        SELECT SCOPE_IDENTITY() AS Id;
    END
    ELSE
    BEGIN
        UPDATE dbo.Customers
        SET FullName = @FullName, Gender = @Gender, Birthday = @Birthday, Phone = @Phone,
            Email = @Email, Address = @Address, IdNumber = @IdNumber,
            MembershipRankId = @MembershipRankId, Note = @Note,
            UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
        WHERE Id = @Id;
        SELECT @Id AS Id;
    END
END
GO

PRINT N'Hoàn tất tạo stored procedure.' ;
GO
