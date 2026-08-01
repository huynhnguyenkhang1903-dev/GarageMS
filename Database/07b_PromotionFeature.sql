/* =============================================================
   GARAGE MS - TÍNH NĂNG KHUYẾN MÃI (07b)
   -------------------------------------------------------------
   Bảng khuyến mãi + chuỗi sinh mã + quyền mới.
   Idempotent: chạy được trên DB mới lẫn DB đã tồn tại.
   ============================================================= */

USE [GarageMS];
GO

/* -------------------------------------------------------------
   1. CHUỖI SINH MÃ KHUYẾN MÃI
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Sequences WHERE SeqName = N'Promotion')
    INSERT INTO dbo.Sequences (SeqName, Prefix, CurrentValue, MinLength) VALUES (N'Promotion', N'KM', 0, 6);
GO

/* -------------------------------------------------------------
   2. BẢNG KHUYẾN MÃI
      - Khách hàng tạo đề xuất (PENDING) -> admin duyệt/từ chối.
      - ProposedByCustomerId = khách đề xuất (NULL nếu admin tạo trực tiếp).
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Promotions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Promotions
(
    Id                   INT IDENTITY(1,1)  NOT NULL,
    Code                 NVARCHAR(20)       NOT NULL,
    Title                NVARCHAR(200)      NOT NULL,
    Description          NVARCHAR(MAX)      NULL,
    DiscountPercent      DECIMAL(5,2)       NOT NULL CONSTRAINT DF_Promotions_Discount DEFAULT 0,
    StartDate            DATETIME2(0)       NOT NULL,
    EndDate              DATETIME2(0)       NOT NULL,
    Status               NVARCHAR(20)       NOT NULL CONSTRAINT DF_Promotions_Status DEFAULT N'PENDING',
    ProposedByCustomerId INT                NULL,
    ApprovedBy           NVARCHAR(50)       NULL,
    ApprovedAt           DATETIME2(0)       NULL,
    RejectReason         NVARCHAR(255)      NULL,
    Note                 NVARCHAR(255)      NULL,
    CreatedBy            NVARCHAR(50)       NULL,
    CreatedAt            DATETIME2(0)       NOT NULL CONSTRAINT DF_Promotions_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt            DATETIME2(0)       NULL,
    UpdatedBy            NVARCHAR(50)       NULL,
    CONSTRAINT PK_Promotions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Promotions_Code UNIQUE (Code),
    CONSTRAINT FK_Promotions_Customer FOREIGN KEY (ProposedByCustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT CK_Promotions_Status CHECK (Status IN (N'PENDING', N'APPROVED', N'REJECTED', N'CANCELLED')),
    CONSTRAINT CK_Promotions_Discount CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100),
    CONSTRAINT CK_Promotions_Date CHECK (EndDate >= StartDate)
);
CREATE INDEX IX_Promotions_Status ON dbo.Promotions(Status);
CREATE INDEX IX_Promotions_Customer ON dbo.Promotions(ProposedByCustomerId);
END
GO

/* -------------------------------------------------------------
   3. QUYỀN MỚI: PROMOTION_VIEW / CREATE / APPROVE / DELETE
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE Code = N'PROMOTION_VIEW')
    INSERT INTO dbo.Permissions (Module, Code, Name, Description)
    VALUES (N'PROMOTION', N'PROMOTION_VIEW', N'Xem khuyến mãi', N'Xem danh sách khuyến mãi');
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE Code = N'PROMOTION_CREATE')
    INSERT INTO dbo.Permissions (Module, Code, Name, Description)
    VALUES (N'PROMOTION', N'PROMOTION_CREATE', N'Tạo khuyến mãi', N'Tạo đề xuất khuyến mãi');
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE Code = N'PROMOTION_APPROVE')
    INSERT INTO dbo.Permissions (Module, Code, Name, Description)
    VALUES (N'PROMOTION', N'PROMOTION_APPROVE', N'Duyệt khuyến mãi', N'Duyệt/từ chối khuyến mãi');
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE Code = N'PROMOTION_DELETE')
    INSERT INTO dbo.Permissions (Module, Code, Name, Description)
    VALUES (N'PROMOTION', N'PROMOTION_DELETE', N'Xóa khuyến mãi', N'Xóa khuyến mãi');
GO

/* -------------------------------------------------------------
   4. GÁN QUYỀN
      - OWNER: toàn quyền (các quyền mới).
      - CUSTOMER: xem + tạo đề xuất khuyến mãi.
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp
               JOIN dbo.Roles r ON rp.RoleId = r.Id
               JOIN dbo.Permissions p ON rp.PermissionId = p.Id
               WHERE r.Code = N'OWNER' AND p.Code = N'PROMOTION_VIEW')
BEGIN
    INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
    SELECT r.Id, p.Id
    FROM dbo.Roles r CROSS JOIN dbo.Permissions p
    WHERE r.Code = N'OWNER' AND p.Code IN (N'PROMOTION_VIEW', N'PROMOTION_CREATE', N'PROMOTION_APPROVE', N'PROMOTION_DELETE');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp
               JOIN dbo.Roles r ON rp.RoleId = r.Id
               JOIN dbo.Permissions p ON rp.PermissionId = p.Id
               WHERE r.Code = N'CUSTOMER' AND p.Code = N'PROMOTION_VIEW')
BEGIN
    INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
    SELECT r.Id, p.Id
    FROM dbo.Roles r
    JOIN dbo.Permissions p ON p.Code IN (N'PROMOTION_VIEW', N'PROMOTION_CREATE')
    WHERE r.Code = N'CUSTOMER';
END
GO

PRINT N'Hoàn tất tính năng khuyến mãi.';
GO
