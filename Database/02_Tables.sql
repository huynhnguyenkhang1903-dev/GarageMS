/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 02_Tables.sql
   MỤC ĐÍCH: Tạo toàn bộ bảng dữ liệu (chuẩn hóa 3NF)
             kèm Primary Key, Foreign Key, Unique, Check Constraint.
   ============================================================= */

USE [GarageMS];
GO

/* ==================================================================
   NHÓM 1: MASTER DATA - HẠNG THÀNH VIÊN, KHÁCH HÀNG, XE, DỊCH VỤ,
           PHỤ TÙNG, NHÀ CUNG CẤP, KHO
   ================================================================== */

-- Bảng hạng thành viên (tích điểm khách hàng)
IF OBJECT_ID(N'dbo.MembershipRanks', N'U') IS NULL
BEGIN
CREATE TABLE dbo.MembershipRanks
(
    Id               INT IDENTITY(1,1)  NOT NULL,
    Code             NVARCHAR(20)       NOT NULL,
    Name             NVARCHAR(100)      NOT NULL,
    MinPoints        INT                NOT NULL CONSTRAINT DF_MembershipRanks_MinPoints DEFAULT 0,
    DiscountPercent  DECIMAL(5,2)       NOT NULL CONSTRAINT DF_MembershipRanks_Discount DEFAULT 0,
    Description      NVARCHAR(255)      NULL,
    IsActive         BIT                NOT NULL CONSTRAINT DF_MembershipRanks_IsActive DEFAULT 1,
    CONSTRAINT PK_MembershipRanks PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_MembershipRanks_Code UNIQUE (Code),
    CONSTRAINT UQ_MembershipRanks_Name UNIQUE (Name),
    CONSTRAINT CK_MembershipRanks_MinPoints CHECK (MinPoints >= 0),
    CONSTRAINT CK_MembershipRanks_Discount CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100)
);
END
GO

-- Bảng khách hàng
IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Customers
(
    Id                INT IDENTITY(1,1)  NOT NULL,
    Code              NVARCHAR(20)       NOT NULL,
    FullName          NVARCHAR(100)      NOT NULL,
    Gender            NVARCHAR(10)       NULL,
    Birthday          DATE               NULL,
    Phone             NVARCHAR(20)       NOT NULL,
    Email             NVARCHAR(100)      NULL,
    Address           NVARCHAR(255)      NULL,
    IdNumber          NVARCHAR(20)       NULL,
    MembershipRankId  INT                NULL,
    Points            INT                NOT NULL CONSTRAINT DF_Customers_Points DEFAULT 0,
    TotalSpent        DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Customers_TotalSpent DEFAULT 0,
    DebtAmount        DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Customers_Debt DEFAULT 0,
    Note              NVARCHAR(MAX)      NULL,
    IsActive          BIT                NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT 1,
    CreatedAt         DATETIME2(0)       NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy         NVARCHAR(50)       NULL,
    UpdatedAt         DATETIME2(0)       NULL,
    UpdatedBy         NVARCHAR(50)       NULL,
    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Customers_Code UNIQUE (Code),
    CONSTRAINT UQ_Customers_Phone UNIQUE (Phone),
    CONSTRAINT UQ_Customers_IdNumber UNIQUE (IdNumber),
    CONSTRAINT FK_Customers_MembershipRank FOREIGN KEY (MembershipRankId)
        REFERENCES dbo.MembershipRanks(Id),
    CONSTRAINT CK_Customers_Gender CHECK (Gender IS NULL OR Gender IN (N'Nam', N'Nữ', N'Khác')),
    CONSTRAINT CK_Customers_Points CHECK (Points >= 0),
    CONSTRAINT CK_Customers_TotalSpent CHECK (TotalSpent >= 0),
    CONSTRAINT CK_Customers_Debt CHECK (DebtAmount >= 0)
);
CREATE INDEX IX_Customers_Phone ON dbo.Customers(Phone);
CREATE INDEX IX_Customers_FullName ON dbo.Customers(FullName);
CREATE INDEX IX_Customers_Email ON dbo.Customers(Email);
CREATE INDEX IX_Customers_Rank ON dbo.Customers(MembershipRankId);
CREATE INDEX IX_Customers_IsActive ON dbo.Customers(IsActive);
END
GO

-- Bảng hãng xe
IF OBJECT_ID(N'dbo.VehicleBrands', N'U') IS NULL
BEGIN
CREATE TABLE dbo.VehicleBrands
(
    Id       INT IDENTITY(1,1)  NOT NULL,
    Code     NVARCHAR(20)       NOT NULL,
    Name     NVARCHAR(100)      NOT NULL,
    Country  NVARCHAR(50)       NULL,
    IsActive BIT                NOT NULL CONSTRAINT DF_VehicleBrands_IsActive DEFAULT 1,
    CONSTRAINT PK_VehicleBrands PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_VehicleBrands_Code UNIQUE (Code),
    CONSTRAINT UQ_VehicleBrands_Name UNIQUE (Name)
);
END
GO

-- Bảng dòng xe
IF OBJECT_ID(N'dbo.VehicleModels', N'U') IS NULL
BEGIN
CREATE TABLE dbo.VehicleModels
(
    Id       INT IDENTITY(1,1)  NOT NULL,
    Code     NVARCHAR(20)       NOT NULL,
    Name     NVARCHAR(100)      NOT NULL,
    BrandId  INT                NOT NULL,
    BodyType NVARCHAR(50)       NULL,
    IsActive BIT                NOT NULL CONSTRAINT DF_VehicleModels_IsActive DEFAULT 1,
    CONSTRAINT PK_VehicleModels PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_VehicleModels_Code UNIQUE (Code),
    CONSTRAINT UQ_VehicleModels_Brand_Name UNIQUE (BrandId, Name),
    CONSTRAINT FK_VehicleModels_Brand FOREIGN KEY (BrandId)
        REFERENCES dbo.VehicleBrands(Id)
);
CREATE INDEX IX_VehicleModels_Brand ON dbo.VehicleModels(BrandId);
END
GO

-- Bảng xe của khách hàng
IF OBJECT_ID(N'dbo.Vehicles', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Vehicles
(
    Id              INT IDENTITY(1,1)  NOT NULL,
    PlateNumber     NVARCHAR(20)       NOT NULL,
    VIN             NVARCHAR(30)       NULL,
    EngineNumber    NVARCHAR(30)       NULL,
    ChassisNumber   NVARCHAR(30)       NULL,
    ModelId         INT                NULL,
    Color           NVARCHAR(30)       NULL,
    YearManufacture INT                NULL,
    Mileage         INT                NOT NULL CONSTRAINT DF_Vehicles_Mileage DEFAULT 0,
    CustomerId      INT                NOT NULL,
    FuelType        NVARCHAR(20)       NULL,
    Gearbox         NVARCHAR(20)       NULL,
    Note            NVARCHAR(MAX)      NULL,
    IsActive        BIT                NOT NULL CONSTRAINT DF_Vehicles_IsActive DEFAULT 1,
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_Vehicles_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)       NULL,
    CONSTRAINT PK_Vehicles PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Vehicles_Plate UNIQUE (PlateNumber),
    CONSTRAINT UQ_Vehicles_VIN UNIQUE (VIN),
    CONSTRAINT UQ_Vehicles_Engine UNIQUE (EngineNumber),
    CONSTRAINT FK_Vehicles_Model FOREIGN KEY (ModelId) REFERENCES dbo.VehicleModels(Id),
    CONSTRAINT FK_Vehicles_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT CK_Vehicles_Year CHECK (YearManufacture IS NULL OR (YearManufacture BETWEEN 1950 AND 2100)),
    CONSTRAINT CK_Vehicles_Mileage CHECK (Mileage >= 0)
);
CREATE INDEX IX_Vehicles_Plate ON dbo.Vehicles(PlateNumber);
CREATE INDEX IX_Vehicles_VIN ON dbo.Vehicles(VIN);
CREATE INDEX IX_Vehicles_Customer ON dbo.Vehicles(CustomerId);
CREATE INDEX IX_Vehicles_Model ON dbo.Vehicles(ModelId);
END
GO

-- Bảng hình ảnh xe
IF OBJECT_ID(N'dbo.VehicleImages', N'U') IS NULL
BEGIN
CREATE TABLE dbo.VehicleImages
(
    Id          INT IDENTITY(1,1)  NOT NULL,
    VehicleId   INT                NOT NULL,
    ImagePath   NVARCHAR(500)      NOT NULL,
    Caption     NVARCHAR(255)      NULL,
    SortOrder   INT                NOT NULL CONSTRAINT DF_VehicleImages_Sort DEFAULT 0,
    CreatedAt   DATETIME2(0)       NOT NULL CONSTRAINT DF_VehicleImages_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_VehicleImages PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_VehicleImages_Vehicle FOREIGN KEY (VehicleId)
        REFERENCES dbo.Vehicles(Id) ON DELETE CASCADE
);
CREATE INDEX IX_VehicleImages_Vehicle ON dbo.VehicleImages(VehicleId);
END
GO

-- Bảng nhóm dịch vụ
IF OBJECT_ID(N'dbo.ServiceCategories', N'U') IS NULL
BEGIN
CREATE TABLE dbo.ServiceCategories
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Code        NVARCHAR(20)      NOT NULL,
    Name        NVARCHAR(100)     NOT NULL,
    Description NVARCHAR(255)     NULL,
    IsActive    BIT               NOT NULL CONSTRAINT DF_ServiceCategories_IsActive DEFAULT 1,
    CONSTRAINT PK_ServiceCategories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_ServiceCategories_Code UNIQUE (Code),
    CONSTRAINT UQ_ServiceCategories_Name UNIQUE (Name)
);
END
GO

-- Bảng dịch vụ
IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Services
(
    Id              INT IDENTITY(1,1)  NOT NULL,
    Code            NVARCHAR(20)       NOT NULL,
    Name            NVARCHAR(150)      NOT NULL,
    CategoryId      INT                NOT NULL,
    Price           DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Services_Price DEFAULT 0,
    Cost            DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Services_Cost DEFAULT 0,
    DurationMinutes INT                NOT NULL CONSTRAINT DF_Services_Duration DEFAULT 0,
    Description     NVARCHAR(MAX)      NULL,
    WarrantyMonths  INT                NOT NULL CONSTRAINT DF_Services_Warranty DEFAULT 0,
    IsActive        BIT                NOT NULL CONSTRAINT DF_Services_IsActive DEFAULT 1,
    CONSTRAINT PK_Services PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Services_Code UNIQUE (Code),
    CONSTRAINT FK_Services_Category FOREIGN KEY (CategoryId)
        REFERENCES dbo.ServiceCategories(Id),
    CONSTRAINT CK_Services_Price CHECK (Price >= 0),
    CONSTRAINT CK_Services_Cost CHECK (Cost >= 0),
    CONSTRAINT CK_Services_Duration CHECK (DurationMinutes >= 0)
);
CREATE INDEX IX_Services_Category ON dbo.Services(CategoryId);
CREATE INDEX IX_Services_Name ON dbo.Services(Name);
END
GO

-- Bảng nhóm phụ tùng
IF OBJECT_ID(N'dbo.PartCategories', N'U') IS NULL
BEGIN
CREATE TABLE dbo.PartCategories
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Code        NVARCHAR(20)      NOT NULL,
    Name        NVARCHAR(100)     NOT NULL,
    Description NVARCHAR(255)     NULL,
    IsActive    BIT               NOT NULL CONSTRAINT DF_PartCategories_IsActive DEFAULT 1,
    CONSTRAINT PK_PartCategories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PartCategories_Code UNIQUE (Code),
    CONSTRAINT UQ_PartCategories_Name UNIQUE (Name)
);
END
GO

-- Bảng đơn vị tính
IF OBJECT_ID(N'dbo.Units', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Units
(
    Id      INT IDENTITY(1,1) NOT NULL,
    Code    NVARCHAR(20)      NOT NULL,
    Name    NVARCHAR(50)      NOT NULL,
    IsActive BIT              NOT NULL CONSTRAINT DF_Units_IsActive DEFAULT 1,
    CONSTRAINT PK_Units PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Units_Code UNIQUE (Code),
    CONSTRAINT UQ_Units_Name UNIQUE (Name)
);
END
GO

-- Bảng nhà cung cấp
IF OBJECT_ID(N'dbo.Suppliers', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Suppliers
(
    Id            INT IDENTITY(1,1)  NOT NULL,
    Code          NVARCHAR(20)       NOT NULL,
    Name          NVARCHAR(150)      NOT NULL,
    ContactPerson NVARCHAR(100)      NULL,
    Phone         NVARCHAR(20)       NULL,
    Email         NVARCHAR(100)      NULL,
    Address       NVARCHAR(255)      NULL,
    TaxCode       NVARCHAR(30)       NULL,
    Note          NVARCHAR(MAX)      NULL,
    IsActive      BIT                NOT NULL CONSTRAINT DF_Suppliers_IsActive DEFAULT 1,
    CreatedAt     DATETIME2(0)       NOT NULL CONSTRAINT DF_Suppliers_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Suppliers PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Suppliers_Code UNIQUE (Code),
    CONSTRAINT UQ_Suppliers_Phone UNIQUE (Phone)
);
CREATE INDEX IX_Suppliers_Name ON dbo.Suppliers(Name);
END
GO

-- Bảng phụ tùng
IF OBJECT_ID(N'dbo.Parts', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Parts
(
    Id             INT IDENTITY(1,1)  NOT NULL,
    Code           NVARCHAR(50)       NOT NULL,
    Barcode        NVARCHAR(50)       NULL,
    Name           NVARCHAR(200)      NOT NULL,
    CategoryId     INT                NULL,
    UnitId         INT                NULL,
    SupplierId     INT                NULL,
    CostPrice      DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Parts_CostPrice DEFAULT 0,
    SalePrice      DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Parts_SalePrice DEFAULT 0,
    MinStock       DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Parts_MinStock DEFAULT 0,
    Location       NVARCHAR(50)       NULL,
    WarrantyMonths INT                NOT NULL CONSTRAINT DF_Parts_Warranty DEFAULT 0,
    Description    NVARCHAR(MAX)      NULL,
    IsActive       BIT                NOT NULL CONSTRAINT DF_Parts_IsActive DEFAULT 1,
    CreatedAt      DATETIME2(0)       NOT NULL CONSTRAINT DF_Parts_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2(0)       NULL,
    CONSTRAINT PK_Parts PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Parts_Code UNIQUE (Code),
    CONSTRAINT UQ_Parts_Barcode UNIQUE (Barcode),
    CONSTRAINT FK_Parts_Category FOREIGN KEY (CategoryId) REFERENCES dbo.PartCategories(Id),
    CONSTRAINT FK_Parts_Unit FOREIGN KEY (UnitId) REFERENCES dbo.Units(Id),
    CONSTRAINT FK_Parts_Supplier FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(Id),
    CONSTRAINT CK_Parts_CostPrice CHECK (CostPrice >= 0),
    CONSTRAINT CK_Parts_SalePrice CHECK (SalePrice >= 0),
    CONSTRAINT CK_Parts_MinStock CHECK (MinStock >= 0)
);
CREATE INDEX IX_Parts_Name ON dbo.Parts(Name);
CREATE INDEX IX_Parts_Barcode ON dbo.Parts(Barcode);
CREATE INDEX IX_Parts_Category ON dbo.Parts(CategoryId);
CREATE INDEX IX_Parts_Supplier ON dbo.Parts(SupplierId);
END
GO

-- Bảng kho
IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Warehouses
(
    Id        INT IDENTITY(1,1)  NOT NULL,
    Code      NVARCHAR(20)       NOT NULL,
    Name      NVARCHAR(100)      NOT NULL,
    Address   NVARCHAR(255)      NULL,
    ManagerId INT                NULL,
    IsActive  BIT                NOT NULL CONSTRAINT DF_Warehouses_IsActive DEFAULT 1,
    CONSTRAINT PK_Warehouses PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Warehouses_Code UNIQUE (Code),
    CONSTRAINT UQ_Warehouses_Name UNIQUE (Name)
);
END
GO

-- Bảng tồn kho theo kho
IF OBJECT_ID(N'dbo.PartStock', N'U') IS NULL
BEGIN
CREATE TABLE dbo.PartStock
(
    Id          INT IDENTITY(1,1) NOT NULL,
    PartId      INT               NOT NULL,
    WarehouseId INT               NOT NULL,
    Quantity    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PartStock_Quantity DEFAULT 0,
    CONSTRAINT PK_PartStock PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PartStock_Part_Warehouse UNIQUE (PartId, WarehouseId),
    CONSTRAINT FK_PartStock_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT FK_PartStock_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT CK_PartStock_Quantity CHECK (Quantity >= 0)
);
CREATE INDEX IX_PartStock_Warehouse ON dbo.PartStock(WarehouseId);
END
GO

/* ==================================================================
   NHÓM 2: KHO - PHIẾU NHẬP, PHIẾU XUẤT, KIỂM KHO, ĐIỀU CHỈNH TỒN,
           NHẬT KÝ KHO
   ================================================================== */

-- Bảng phiếu nhập kho
IF OBJECT_ID(N'dbo.StockInvoices', N'U') IS NULL
BEGIN
CREATE TABLE dbo.StockInvoices
(
    Id          INT IDENTITY(1,1)  NOT NULL,
    Code        NVARCHAR(20)       NOT NULL,
    WarehouseId INT                NOT NULL,
    SupplierId  INT                NULL,
    TotalAmount DECIMAL(18,2)      NOT NULL CONSTRAINT DF_StockInvoices_Total DEFAULT 0,
    Status      NVARCHAR(20)       NOT NULL CONSTRAINT DF_StockInvoices_Status DEFAULT N'COMPLETED',
    Note        NVARCHAR(MAX)      NULL,
    CreatedAt   DATETIME2(0)       NOT NULL CONSTRAINT DF_StockInvoices_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy   NVARCHAR(50)       NULL,
    CancelledAt DATETIME2(0)       NULL,
    CancelledBy NVARCHAR(50)       NULL,
    CONSTRAINT PK_StockInvoices PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_StockInvoices_Code UNIQUE (Code),
    CONSTRAINT FK_StockInvoices_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT FK_StockInvoices_Supplier FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(Id),
    CONSTRAINT CK_StockInvoices_Status CHECK (Status IN (N'COMPLETED', N'CANCELLED'))
);
CREATE INDEX IX_StockInvoices_CreatedAt ON dbo.StockInvoices(CreatedAt);
END
GO

-- Bảng chi tiết phiếu nhập
IF OBJECT_ID(N'dbo.StockInvoiceItems', N'U') IS NULL
BEGIN
CREATE TABLE dbo.StockInvoiceItems
(
    Id             INT IDENTITY(1,1) NOT NULL,
    StockInvoiceId INT               NOT NULL,
    PartId         INT               NOT NULL,
    Quantity       DECIMAL(18,2)     NOT NULL CONSTRAINT DF_StockInvoiceItems_Qty DEFAULT 0,
    CostPrice      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_StockInvoiceItems_Cost DEFAULT 0,
    ExpiryDate     DATE              NULL,
    CONSTRAINT PK_StockInvoiceItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_StockInvoiceItems_Invoice FOREIGN KEY (StockInvoiceId)
        REFERENCES dbo.StockInvoices(Id) ON DELETE CASCADE,
    CONSTRAINT FK_StockInvoiceItems_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT CK_StockInvoiceItems_Qty CHECK (Quantity > 0),
    CONSTRAINT CK_StockInvoiceItems_Cost CHECK (CostPrice >= 0)
);
CREATE INDEX IX_StockInvoiceItems_Invoice ON dbo.StockInvoiceItems(StockInvoiceId);
CREATE INDEX IX_StockInvoiceItems_Part ON dbo.StockInvoiceItems(PartId);
END
GO

-- Bảng phiếu xuất kho
IF OBJECT_ID(N'dbo.StockOutInvoices', N'U') IS NULL
BEGIN
CREATE TABLE dbo.StockOutInvoices
(
    Id              INT IDENTITY(1,1)  NOT NULL,
    Code            NVARCHAR(20)       NOT NULL,
    WarehouseId     INT                NOT NULL,
    EmployeeId      INT                NULL,
    Reason          NVARCHAR(20)       NOT NULL CONSTRAINT DF_StockOutInvoices_Reason DEFAULT N'REPAIR',
    ReferenceCode   NVARCHAR(50)       NULL,
    Note            NVARCHAR(MAX)      NULL,
    Status          NVARCHAR(20)       NOT NULL CONSTRAINT DF_StockOutInvoices_Status DEFAULT N'COMPLETED',
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_StockOutInvoices_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy       NVARCHAR(50)       NULL,
    CancelledAt     DATETIME2(0)       NULL,
    CancelledBy     NVARCHAR(50)       NULL,
    CONSTRAINT PK_StockOutInvoices PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_StockOutInvoices_Code UNIQUE (Code),
    CONSTRAINT FK_StockOutInvoices_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT CK_StockOutInvoices_Reason CHECK (Reason IN (N'REPAIR', N'SALE', N'RETURN_SUPPLIER', N'WASTE', N'TRANSFER')),
    CONSTRAINT CK_StockOutInvoices_Status CHECK (Status IN (N'COMPLETED', N'CANCELLED'))
);
CREATE INDEX IX_StockOutInvoices_CreatedAt ON dbo.StockOutInvoices(CreatedAt);
END
GO

-- Bảng chi tiết phiếu xuất
IF OBJECT_ID(N'dbo.StockOutInvoiceItems', N'U') IS NULL
BEGIN
CREATE TABLE dbo.StockOutInvoiceItems
(
    Id                INT IDENTITY(1,1) NOT NULL,
    StockOutInvoiceId INT               NOT NULL,
    PartId            INT               NOT NULL,
    Quantity          DECIMAL(18,2)     NOT NULL CONSTRAINT DF_StockOutInvoiceItems_Qty DEFAULT 0,
    SalePrice         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_StockOutInvoiceItems_Price DEFAULT 0,
    CONSTRAINT PK_StockOutInvoiceItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_StockOutInvoiceItems_Invoice FOREIGN KEY (StockOutInvoiceId)
        REFERENCES dbo.StockOutInvoices(Id) ON DELETE CASCADE,
    CONSTRAINT FK_StockOutInvoiceItems_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT CK_StockOutInvoiceItems_Qty CHECK (Quantity > 0),
    CONSTRAINT CK_StockOutInvoiceItems_Price CHECK (SalePrice >= 0)
);
CREATE INDEX IX_StockOutInvoiceItems_Invoice ON dbo.StockOutInvoiceItems(StockOutInvoiceId);
CREATE INDEX IX_StockOutInvoiceItems_Part ON dbo.StockOutInvoiceItems(PartId);
END
GO

-- Bảng phiếu kiểm kho
IF OBJECT_ID(N'dbo.InventoryCounts', N'U') IS NULL
BEGIN
CREATE TABLE dbo.InventoryCounts
(
    Id          INT IDENTITY(1,1)  NOT NULL,
    Code        NVARCHAR(20)       NOT NULL,
    WarehouseId INT                NOT NULL,
    CountDate   DATETIME2(0)       NOT NULL CONSTRAINT DF_InventoryCounts_Date DEFAULT SYSUTCDATETIME(),
    Status      NVARCHAR(20)       NOT NULL CONSTRAINT DF_InventoryCounts_Status DEFAULT N'OPEN',
    Note        NVARCHAR(MAX)      NULL,
    CreatedBy   NVARCHAR(50)       NULL,
    CompletedAt DATETIME2(0)       NULL,
    CompletedBy NVARCHAR(50)       NULL,
    CONSTRAINT PK_InventoryCounts PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_InventoryCounts_Code UNIQUE (Code),
    CONSTRAINT FK_InventoryCounts_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT CK_InventoryCounts_Status CHECK (Status IN (N'OPEN', N'IN_PROGRESS', N'COMPLETED'))
);
END
GO

-- Bảng chi tiết kiểm kho
IF OBJECT_ID(N'dbo.InventoryCountItems', N'U') IS NULL
BEGIN
CREATE TABLE dbo.InventoryCountItems
(
    Id                 INT IDENTITY(1,1) NOT NULL,
    InventoryCountId   INT               NOT NULL,
    PartId             INT               NOT NULL,
    SystemQuantity     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_InventoryCountItems_System DEFAULT 0,
    ActualQuantity     DECIMAL(18,2)     NULL,
    Difference         DECIMAL(18,2)     NULL,
    CONSTRAINT PK_InventoryCountItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_InventoryCountItems_Count_Part UNIQUE (InventoryCountId, PartId),
    CONSTRAINT FK_InventoryCountItems_Count FOREIGN KEY (InventoryCountId)
        REFERENCES dbo.InventoryCounts(Id) ON DELETE CASCADE,
    CONSTRAINT FK_InventoryCountItems_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id)
);
CREATE INDEX IX_InventoryCountItems_Count ON dbo.InventoryCountItems(InventoryCountId);
END
GO

-- Bảng điều chỉnh tồn kho
IF OBJECT_ID(N'dbo.InventoryAdjustments', N'U') IS NULL
BEGIN
CREATE TABLE dbo.InventoryAdjustments
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Code        NVARCHAR(20)      NOT NULL,
    WarehouseId INT               NOT NULL,
    PartId      INT               NOT NULL,
    Reason      NVARCHAR(255)     NOT NULL,
    OldQuantity DECIMAL(18,2)     NOT NULL,
    NewQuantity DECIMAL(18,2)     NOT NULL,
    CreatedAt   DATETIME2(0)      NOT NULL CONSTRAINT DF_InventoryAdjustments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy   NVARCHAR(50)      NULL,
    CONSTRAINT PK_InventoryAdjustments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_InventoryAdjustments_Code UNIQUE (Code),
    CONSTRAINT FK_InventoryAdjustments_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT FK_InventoryAdjustments_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT CK_InventoryAdjustments_Qty CHECK (OldQuantity >= 0 AND NewQuantity >= 0)
);
END
GO

-- Bảng nhật ký kho
IF OBJECT_ID(N'dbo.StockLogs', N'U') IS NULL
BEGIN
CREATE TABLE dbo.StockLogs
(
    Id             BIGINT IDENTITY(1,1) NOT NULL,
    PartId         INT                  NOT NULL,
    WarehouseId    INT                  NOT NULL,
    ChangeType     NVARCHAR(20)         NOT NULL,
    ReferenceCode  NVARCHAR(50)         NULL,
    QuantityChange DECIMAL(18,2)        NOT NULL,
    QuantityBefore DECIMAL(18,2)        NOT NULL,
    QuantityAfter  DECIMAL(18,2)        NOT NULL,
    CreatedAt      DATETIME2(0)         NOT NULL CONSTRAINT DF_StockLogs_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy      NVARCHAR(50)         NULL,
    CONSTRAINT PK_StockLogs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_StockLogs_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT FK_StockLogs_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT CK_StockLogs_Type CHECK (ChangeType IN (N'IN', N'OUT', N'ADJUST', N'COUNT_CORRECT'))
);
CREATE INDEX IX_StockLogs_Part ON dbo.StockLogs(PartId);
CREATE INDEX IX_StockLogs_Warehouse ON dbo.StockLogs(WarehouseId);
CREATE INDEX IX_StockLogs_CreatedAt ON dbo.StockLogs(CreatedAt);
END
GO

/* ==================================================================
   NHÓM 3: NHÂN SỰ (PHÒNG BAN, CHỨC DANH, NHÂN VIÊN, CA LÀM,
           CHẤM CÔNG, LƯƠNG, THƯỞNG, PHẠT)
   ================================================================== */

-- Bảng phòng ban
IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Departments
(
    Id   INT IDENTITY(1,1) NOT NULL,
    Code NVARCHAR(20)      NOT NULL,
    Name NVARCHAR(100)     NOT NULL,
    IsActive BIT           NOT NULL CONSTRAINT DF_Departments_IsActive DEFAULT 1,
    CONSTRAINT PK_Departments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Departments_Code UNIQUE (Code),
    CONSTRAINT UQ_Departments_Name UNIQUE (Name)
);
END
GO

-- Bảng chức danh
IF OBJECT_ID(N'dbo.Positions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Positions
(
    Id           INT IDENTITY(1,1) NOT NULL,
    Code         NVARCHAR(20)      NOT NULL,
    Name         NVARCHAR(100)     NOT NULL,
    DepartmentId INT               NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Positions_IsActive DEFAULT 1,
    CONSTRAINT PK_Positions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Positions_Code UNIQUE (Code),
    CONSTRAINT UQ_Positions_Name UNIQUE (Name),
    CONSTRAINT FK_Positions_Department FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments(Id)
);
END
GO

-- Bảng nhân viên
IF OBJECT_ID(N'dbo.Employees', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Employees
(
    Id             INT IDENTITY(1,1)  NOT NULL,
    Code           NVARCHAR(20)       NOT NULL,
    FullName       NVARCHAR(100)      NOT NULL,
    Gender         NVARCHAR(10)       NULL,
    Birthday       DATE               NULL,
    Phone          NVARCHAR(20)       NULL,
    Email          NVARCHAR(100)      NULL,
    Address        NVARCHAR(255)      NULL,
    IdNumber       NVARCHAR(20)       NULL,
    DepartmentId   INT                NULL,
    PositionId     INT                NULL,
    HireDate       DATE               NULL,
    BaseSalary     DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Employees_BaseSalary DEFAULT 0,
    PayRate        DECIMAL(5,2)       NOT NULL CONSTRAINT DF_Employees_PayRate DEFAULT 1,
    BankAccount    NVARCHAR(30)       NULL,
    BankName       NVARCHAR(100)      NULL,
    PhotoPath      NVARCHAR(500)      NULL,
    Status         NVARCHAR(20)       NOT NULL CONSTRAINT DF_Employees_Status DEFAULT N'ACTIVE',
    Note           NVARCHAR(MAX)      NULL,
    IsActive       BIT                NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT 1,
    CreatedAt      DATETIME2(0)       NOT NULL CONSTRAINT DF_Employees_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2(0)       NULL,
    CONSTRAINT PK_Employees PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Employees_Code UNIQUE (Code),
    CONSTRAINT UQ_Employees_Phone UNIQUE (Phone),
    CONSTRAINT UQ_Employees_IdNumber UNIQUE (IdNumber),
    CONSTRAINT FK_Employees_Department FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments(Id),
    CONSTRAINT FK_Employees_Position FOREIGN KEY (PositionId) REFERENCES dbo.Positions(Id),
    CONSTRAINT CK_Employees_Status CHECK (Status IN (N'ACTIVE', N'ON_LEAVE', N'TERMINATED')),
    CONSTRAINT CK_Employees_BaseSalary CHECK (BaseSalary >= 0)
);
CREATE INDEX IX_Employees_FullName ON dbo.Employees(FullName);
CREATE INDEX IX_Employees_Department ON dbo.Employees(DepartmentId);
CREATE INDEX IX_Employees_Position ON dbo.Employees(PositionId);
END
GO

-- Bảng ca làm việc
IF OBJECT_ID(N'dbo.Shifts', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Shifts
(
    Id        INT IDENTITY(1,1) NOT NULL,
    Code      NVARCHAR(20)      NOT NULL,
    Name      NVARCHAR(100)     NOT NULL,
    StartTime TIME(0)           NOT NULL,
    EndTime   TIME(0)           NOT NULL,
    Note      NVARCHAR(255)     NULL,
    IsActive  BIT               NOT NULL CONSTRAINT DF_Shifts_IsActive DEFAULT 1,
    CONSTRAINT PK_Shifts PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Shifts_Code UNIQUE (Code),
    CONSTRAINT UQ_Shifts_Name UNIQUE (Name)
);
END
GO

-- Bảng chấm công
IF OBJECT_ID(N'dbo.Attendances', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Attendances
(
    Id             INT IDENTITY(1,1) NOT NULL,
    EmployeeId     INT               NOT NULL,
    ShiftId        INT               NULL,
    AttendanceDate DATE              NOT NULL,
    CheckIn        DATETIME2(0)      NULL,
    CheckOut       DATETIME2(0)      NULL,
    IsLate         BIT               NOT NULL CONSTRAINT DF_Attendances_IsLate DEFAULT 0,
    IsEarlyLeave   BIT               NOT NULL CONSTRAINT DF_Attendances_Early DEFAULT 0,
    IsAbsent       BIT               NOT NULL CONSTRAINT DF_Attendances_Absent DEFAULT 0,
    WorkHours      DECIMAL(5,2)      NOT NULL CONSTRAINT DF_Attendances_WorkHours DEFAULT 0,
    Note           NVARCHAR(255)     NULL,
    CONSTRAINT PK_Attendances PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Attendances_Employee_Date UNIQUE (EmployeeId, AttendanceDate),
    CONSTRAINT FK_Attendances_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_Attendances_Shift FOREIGN KEY (ShiftId) REFERENCES dbo.Shifts(Id),
    CONSTRAINT CK_Attendances_WorkHours CHECK (WorkHours >= 0)
);
CREATE INDEX IX_Attendances_Date ON dbo.Attendances(AttendanceDate);
END
GO

-- Bảng kỳ lương
IF OBJECT_ID(N'dbo.SalaryPeriods', N'U') IS NULL
BEGIN
CREATE TABLE dbo.SalaryPeriods
(
    Id         INT IDENTITY(1,1) NOT NULL,
    Code       NVARCHAR(20)      NOT NULL,
    PeriodName NVARCHAR(50)      NOT NULL,
    StartDate  DATE              NOT NULL,
    EndDate    DATE              NOT NULL,
    Status     NVARCHAR(20)      NOT NULL CONSTRAINT DF_SalaryPeriods_Status DEFAULT N'OPEN',
    CONSTRAINT PK_SalaryPeriods PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_SalaryPeriods_Code UNIQUE (Code),
    CONSTRAINT UQ_SalaryPeriods_Name UNIQUE (PeriodName),
    CONSTRAINT CK_SalaryPeriods_Status CHECK (Status IN (N'OPEN', N'LOCKED')),
    CONSTRAINT CK_SalaryPeriods_Date CHECK (EndDate >= StartDate)
);
END
GO

-- Bảng bảng lương chi tiết theo kỳ
IF OBJECT_ID(N'dbo.Salaries', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Salaries
(
    Id             INT IDENTITY(1,1) NOT NULL,
    EmployeeId     INT               NOT NULL,
    PeriodId       INT               NOT NULL,
    BaseSalary     DECIMAL(18,2)     NOT NULL DEFAULT 0,
    WorkDays       INT               NOT NULL DEFAULT 0,
    PaidLeaveDays  INT               NOT NULL DEFAULT 0,
    UnpaidLeaveDays INT              NOT NULL DEFAULT 0,
    OvertimeHours  DECIMAL(5,2)      NOT NULL DEFAULT 0,
    OvertimePay    DECIMAL(18,2)     NOT NULL DEFAULT 0,
    Allowance      DECIMAL(18,2)     NOT NULL DEFAULT 0,
    BonusAmount    DECIMAL(18,2)     NOT NULL DEFAULT 0,
    FineAmount     DECIMAL(18,2)     NOT NULL DEFAULT 0,
    SocialInsurance DECIMAL(18,2)    NOT NULL DEFAULT 0,
    AdvanceAmount  DECIMAL(18,2)     NOT NULL DEFAULT 0,
    NetSalary      DECIMAL(18,2)     NOT NULL DEFAULT 0,
    Status         NVARCHAR(20)      NOT NULL DEFAULT N'DRAFT',
    PaidDate       DATETIME2(0)      NULL,
    Note           NVARCHAR(MAX)     NULL,
    CONSTRAINT PK_Salaries PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Salaries_Employee_Period UNIQUE (EmployeeId, PeriodId),
    CONSTRAINT FK_Salaries_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_Salaries_Period FOREIGN KEY (PeriodId) REFERENCES dbo.SalaryPeriods(Id),
    CONSTRAINT CK_Salaries_Status CHECK (Status IN (N'DRAFT', N'PAID'))
);
CREATE INDEX IX_Salaries_Period ON dbo.Salaries(PeriodId);
END
GO

-- Bảng thưởng
IF OBJECT_ID(N'dbo.Bonuses', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Bonuses
(
    Id         INT IDENTITY(1,1) NOT NULL,
    EmployeeId INT               NOT NULL,
    PeriodId   INT               NULL,
    BonusDate  DATETIME2(0)      NOT NULL CONSTRAINT DF_Bonuses_Date DEFAULT SYSUTCDATETIME(),
    Amount     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Bonuses_Amount DEFAULT 0,
    Reason     NVARCHAR(255)     NULL,
    CreatedBy  NVARCHAR(50)      NULL,
    CONSTRAINT PK_Bonuses PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Bonuses_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_Bonuses_Period FOREIGN KEY (PeriodId) REFERENCES dbo.SalaryPeriods(Id),
    CONSTRAINT CK_Bonuses_Amount CHECK (Amount >= 0)
);
CREATE INDEX IX_Bonuses_Employee ON dbo.Bonuses(EmployeeId);
END
GO

-- Bảng phạt
IF OBJECT_ID(N'dbo.Fines', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Fines
(
    Id         INT IDENTITY(1,1) NOT NULL,
    EmployeeId INT               NOT NULL,
    PeriodId   INT               NULL,
    FineDate   DATETIME2(0)      NOT NULL CONSTRAINT DF_Fines_Date DEFAULT SYSUTCDATETIME(),
    Amount     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Fines_Amount DEFAULT 0,
    Reason     NVARCHAR(255)     NULL,
    CreatedBy  NVARCHAR(50)      NULL,
    CONSTRAINT PK_Fines PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Fines_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_Fines_Period FOREIGN KEY (PeriodId) REFERENCES dbo.SalaryPeriods(Id),
    CONSTRAINT CK_Fines_Amount CHECK (Amount >= 0)
);
CREATE INDEX IX_Fines_Employee ON dbo.Fines(EmployeeId);
END
GO

/* ==================================================================
   NHÓM 4: VẬN HÀNH - PHIẾU SỬA CHỮA, HÓA ĐƠN, THANH TOÁN,
           CÔNG NỢ, LỊCH HẸN
   ================================================================== */

-- Bảng phiếu sửa chữa
IF OBJECT_ID(N'dbo.RepairOrders', N'U') IS NULL
BEGIN
CREATE TABLE dbo.RepairOrders
(
    Id                    INT IDENTITY(1,1)  NOT NULL,
    Code                  NVARCHAR(20)       NOT NULL,
    CustomerId            INT                NOT NULL,
    VehicleId             INT                NOT NULL,
    AdvisorId             INT                NULL,
    Status                NVARCHAR(20)       NOT NULL CONSTRAINT DF_RepairOrders_Status DEFAULT N'NEW',
    ReceivedDate          DATETIME2(0)       NOT NULL CONSTRAINT DF_RepairOrders_Received DEFAULT SYSUTCDATETIME(),
    ReceivedOdometer      INT                NULL,
    FuelLevel             NVARCHAR(20)       NULL,
    Complaint             NVARCHAR(MAX)      NULL,
    Diagnosis             NVARCHAR(MAX)      NULL,
    DiagnosisByEmployeeId INT                NULL,
    DiagnosisDate         DATETIME2(0)       NULL,
    EstimatedCost         DECIMAL(18,2)      NOT NULL CONSTRAINT DF_RepairOrders_Estimated DEFAULT 0,
    ApprovedBy            INT                NULL,
    ApprovedDate          DATETIME2(0)       NULL,
    DueDate               DATETIME2(0)       NULL,
    CompletedDate         DATETIME2(0)       NULL,
    DeliveredDate         DATETIME2(0)       NULL,
    IsUrgent              BIT                NOT NULL CONSTRAINT DF_RepairOrders_Urgent DEFAULT 0,
    Note                  NVARCHAR(MAX)      NULL,
    CreatedAt             DATETIME2(0)       NOT NULL CONSTRAINT DF_RepairOrders_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy             NVARCHAR(50)       NULL,
    UpdatedAt             DATETIME2(0)       NULL,
    UpdatedBy             NVARCHAR(50)       NULL,
    CONSTRAINT PK_RepairOrders PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_RepairOrders_Code UNIQUE (Code),
    CONSTRAINT FK_RepairOrders_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT FK_RepairOrders_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
    CONSTRAINT FK_RepairOrders_Advisor FOREIGN KEY (AdvisorId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_RepairOrders_DiagnosisBy FOREIGN KEY (DiagnosisByEmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_RepairOrders_ApprovedBy FOREIGN KEY (ApprovedBy) REFERENCES dbo.Employees(Id),
    CONSTRAINT CK_RepairOrders_Status CHECK (Status IN
        (N'NEW', N'DIAGNOSED', N'QUOTED', N'APPROVED', N'ASSIGNED',
         N'IN_PROGRESS', N'COMPLETED', N'DELIVERED', N'CANCELLED')),
    CONSTRAINT CK_RepairOrders_Odometer CHECK (ReceivedOdometer IS NULL OR ReceivedOdometer >= 0)
);
CREATE INDEX IX_RepairOrders_Code ON dbo.RepairOrders(Code);
CREATE INDEX IX_RepairOrders_Status ON dbo.RepairOrders(Status);
CREATE INDEX IX_RepairOrders_Received ON dbo.RepairOrders(ReceivedDate);
CREATE INDEX IX_RepairOrders_Customer ON dbo.RepairOrders(CustomerId);
CREATE INDEX IX_RepairOrders_Vehicle ON dbo.RepairOrders(VehicleId);
END
GO

-- Bảng dịch vụ trong phiếu sửa chữa
IF OBJECT_ID(N'dbo.RepairOrderServices', N'U') IS NULL
BEGIN
CREATE TABLE dbo.RepairOrderServices
(
    Id                 INT IDENTITY(1,1) NOT NULL,
    RepairOrderId      INT               NOT NULL,
    ServiceId          INT               NOT NULL,
    Quantity           INT               NOT NULL CONSTRAINT DF_ROS_Quantity DEFAULT 1,
    Price              DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROS_Price DEFAULT 0,
    Discount           DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROS_Discount DEFAULT 0,
    Status             NVARCHAR(20)      NOT NULL CONSTRAINT DF_ROS_Status DEFAULT N'NEW',
    AssignedToEmployeeId INT             NULL,
    StartTime          DATETIME2(0)      NULL,
    EndTime            DATETIME2(0)      NULL,
    Note               NVARCHAR(255)     NULL,
    CONSTRAINT PK_RepairOrderServices PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_ROS_Repair_Service UNIQUE (RepairOrderId, ServiceId),
    CONSTRAINT FK_ROS_RepairOrder FOREIGN KEY (RepairOrderId)
        REFERENCES dbo.RepairOrders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ROS_Service FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
    CONSTRAINT FK_ROS_Technician FOREIGN KEY (AssignedToEmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT CK_ROS_Status CHECK (Status IN (N'NEW', N'IN_PROGRESS', N'COMPLETED', N'CANCELLED')),
    CONSTRAINT CK_ROS_Quantity CHECK (Quantity > 0)
);
CREATE INDEX IX_ROS_RepairOrder ON dbo.RepairOrderServices(RepairOrderId);
END
GO

-- Bảng phụ tùng trong phiếu sửa chữa
IF OBJECT_ID(N'dbo.RepairOrderParts', N'U') IS NULL
BEGIN
CREATE TABLE dbo.RepairOrderParts
(
    Id              INT IDENTITY(1,1) NOT NULL,
    RepairOrderId   INT               NOT NULL,
    PartId          INT               NOT NULL,
    Quantity        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROP_Quantity DEFAULT 1,
    CostPrice       DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROP_Cost DEFAULT 0,
    SalePrice       DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROP_Price DEFAULT 0,
    Discount        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ROP_Discount DEFAULT 0,
    WarehouseId     INT               NULL,
    StockOutItemId  INT               NULL,
    Status          NVARCHAR(20)      NOT NULL CONSTRAINT DF_ROP_Status DEFAULT N'NEW',
    Note            NVARCHAR(255)     NULL,
    CONSTRAINT PK_RepairOrderParts PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_ROP_RepairOrder FOREIGN KEY (RepairOrderId)
        REFERENCES dbo.RepairOrders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ROP_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT FK_ROP_Warehouse FOREIGN KEY (WarehouseId) REFERENCES dbo.Warehouses(Id),
    CONSTRAINT CK_ROP_Status CHECK (Status IN (N'NEW', N'USED', N'RETURNED')),
    CONSTRAINT CK_ROP_Quantity CHECK (Quantity > 0)
);
CREATE INDEX IX_ROP_RepairOrder ON dbo.RepairOrderParts(RepairOrderId);
CREATE INDEX IX_ROP_Part ON dbo.RepairOrderParts(PartId);
END
GO

-- Bảng lịch sử trạng thái phiếu sửa chữa
IF OBJECT_ID(N'dbo.RepairOrderStatusHistory', N'U') IS NULL
BEGIN
CREATE TABLE dbo.RepairOrderStatusHistory
(
    Id            INT IDENTITY(1,1) NOT NULL,
    RepairOrderId INT               NOT NULL,
    FromStatus    NVARCHAR(20)      NULL,
    ToStatus      NVARCHAR(20)      NOT NULL,
    ChangedBy     INT               NULL,
    ChangedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_ROSH_ChangedAt DEFAULT SYSUTCDATETIME(),
    Note          NVARCHAR(255)     NULL,
    CONSTRAINT PK_RepairOrderStatusHistory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_ROSH_RepairOrder FOREIGN KEY (RepairOrderId)
        REFERENCES dbo.RepairOrders(Id) ON DELETE CASCADE
);
CREATE INDEX IX_ROSH_RepairOrder ON dbo.RepairOrderStatusHistory(RepairOrderId);
END
GO

-- Bảng giao việc / tiến độ
IF OBJECT_ID(N'dbo.Assignments', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Assignments
(
    Id            INT IDENTITY(1,1) NOT NULL,
    RepairOrderId INT               NOT NULL,
    ServiceId     INT               NULL,
    TechnicianId  INT               NOT NULL,
    TaskName      NVARCHAR(200)     NOT NULL,
    Description   NVARCHAR(MAX)     NULL,
    Status        NVARCHAR(20)      NOT NULL CONSTRAINT DF_Assignments_Status DEFAULT N'ASSIGNED',
    ProgressPercent INT             NOT NULL CONSTRAINT DF_Assignments_Progress DEFAULT 0,
    StartDate     DATETIME2(0)      NULL,
    DueDate       DATETIME2(0)      NULL,
    CompletedDate DATETIME2(0)      NULL,
    Note          NVARCHAR(255)     NULL,
    CONSTRAINT PK_Assignments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Assignments_RepairOrder FOREIGN KEY (RepairOrderId)
        REFERENCES dbo.RepairOrders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Assignments_Service FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
    CONSTRAINT FK_Assignments_Technician FOREIGN KEY (TechnicianId) REFERENCES dbo.Employees(Id),
    CONSTRAINT CK_Assignments_Status CHECK (Status IN (N'ASSIGNED', N'IN_PROGRESS', N'BLOCKED', N'COMPLETED')),
    CONSTRAINT CK_Assignments_Progress CHECK (ProgressPercent BETWEEN 0 AND 100)
);
CREATE INDEX IX_Assignments_RepairOrder ON dbo.Assignments(RepairOrderId);
CREATE INDEX IX_Assignments_Technician ON dbo.Assignments(TechnicianId);
END
GO

-- Bảng phương thức thanh toán
IF OBJECT_ID(N'dbo.PaymentMethods', N'U') IS NULL
BEGIN
CREATE TABLE dbo.PaymentMethods
(
    Id       INT IDENTITY(1,1) NOT NULL,
    Code     NVARCHAR(20)      NOT NULL,
    Name     NVARCHAR(50)      NOT NULL,
    IsActive BIT               NOT NULL CONSTRAINT DF_PaymentMethods_IsActive DEFAULT 1,
    CONSTRAINT PK_PaymentMethods PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PaymentMethods_Code UNIQUE (Code),
    CONSTRAINT UQ_PaymentMethods_Name UNIQUE (Name)
);
END
GO

-- Bảng hóa đơn
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Invoices
(
    Id             INT IDENTITY(1,1)  NOT NULL,
    Code           NVARCHAR(20)       NOT NULL,
    RepairOrderId  INT                NULL,
    CustomerId     INT                NOT NULL,
    VehicleId      INT                NULL,
    InvoiceDate    DATETIME2(0)       NOT NULL CONSTRAINT DF_Invoices_Date DEFAULT SYSUTCDATETIME(),
    SubTotal       DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_SubTotal DEFAULT 0,
    DiscountAmount DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_Discount DEFAULT 0,
    TaxPercent     DECIMAL(5,2)       NOT NULL CONSTRAINT DF_Invoices_Tax DEFAULT 0,
    TaxAmount      DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_TaxAmount DEFAULT 0,
    TotalAmount    DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_Total DEFAULT 0,
    PaidAmount     DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_Paid DEFAULT 0,
    DebtAmount     DECIMAL(18,2)      NOT NULL CONSTRAINT DF_Invoices_Debt DEFAULT 0,
    Status         NVARCHAR(20)       NOT NULL CONSTRAINT DF_Invoices_Status DEFAULT N'UNPAID',
    Note           NVARCHAR(MAX)      NULL,
    CreatedAt      DATETIME2(0)       NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy      NVARCHAR(50)       NULL,
    VoidedAt       DATETIME2(0)       NULL,
    VoidedBy       NVARCHAR(50)       NULL,
    CONSTRAINT PK_Invoices PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Invoices_Code UNIQUE (Code),
    CONSTRAINT FK_Invoices_RepairOrder FOREIGN KEY (RepairOrderId) REFERENCES dbo.RepairOrders(Id),
    CONSTRAINT FK_Invoices_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT FK_Invoices_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
    CONSTRAINT CK_Invoices_Status CHECK (Status IN (N'UNPAID', N'PARTIAL', N'PAID', N'VOID'))
);
CREATE INDEX IX_Invoices_Code ON dbo.Invoices(Code);
CREATE INDEX IX_Invoices_Date ON dbo.Invoices(InvoiceDate);
CREATE INDEX IX_Invoices_Customer ON dbo.Invoices(CustomerId);
CREATE INDEX IX_Invoices_Status ON dbo.Invoices(Status);
CREATE INDEX IX_Invoices_RepairOrder ON dbo.Invoices(RepairOrderId);
END
GO

-- Bảng chi tiết hóa đơn
IF OBJECT_ID(N'dbo.InvoiceItems', N'U') IS NULL
BEGIN
CREATE TABLE dbo.InvoiceItems
(
    Id                   INT IDENTITY(1,1) NOT NULL,
    InvoiceId            INT               NOT NULL,
    ItemType             NVARCHAR(20)      NOT NULL,
    ServiceId            INT               NULL,
    PartId               INT               NULL,
    Name                 NVARCHAR(200)     NOT NULL,
    Quantity             DECIMAL(18,2)     NOT NULL CONSTRAINT DF_InvoiceItems_Qty DEFAULT 1,
    UnitPrice            DECIMAL(18,2)     NOT NULL CONSTRAINT DF_InvoiceItems_Price DEFAULT 0,
    Discount             DECIMAL(18,2)     NOT NULL CONSTRAINT DF_InvoiceItems_Discount DEFAULT 0,
    Amount               DECIMAL(18,2)     NOT NULL CONSTRAINT DF_InvoiceItems_Amount DEFAULT 0,
    RepairOrderServiceId INT               NULL,
    RepairOrderPartId    INT               NULL,
    CONSTRAINT PK_InvoiceItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_InvoiceItems_Invoice FOREIGN KEY (InvoiceId)
        REFERENCES dbo.Invoices(Id) ON DELETE CASCADE,
    CONSTRAINT FK_InvoiceItems_Service FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
    CONSTRAINT FK_InvoiceItems_Part FOREIGN KEY (PartId) REFERENCES dbo.Parts(Id),
    CONSTRAINT CK_InvoiceItems_Type CHECK (ItemType IN (N'SERVICE', N'PART')),
    CONSTRAINT CK_InvoiceItems_Qty CHECK (Quantity > 0)
);
CREATE INDEX IX_InvoiceItems_Invoice ON dbo.InvoiceItems(InvoiceId);
END
GO

-- Bảng thanh toán
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Payments
(
    Id              INT IDENTITY(1,1)  NOT NULL,
    Code            NVARCHAR(20)       NOT NULL,
    InvoiceId       INT                NOT NULL,
    PaymentMethodId INT                NOT NULL,
    Amount          DECIMAL(18,2)      NOT NULL,
    PaymentDate     DATETIME2(0)       NOT NULL CONSTRAINT DF_Payments_Date DEFAULT SYSUTCDATETIME(),
    Reference       NVARCHAR(100)      NULL,
    Status          NVARCHAR(20)       NOT NULL CONSTRAINT DF_Payments_Status DEFAULT N'SUCCESS',
    Note            NVARCHAR(255)      NULL,
    CreatedAt       DATETIME2(0)       NOT NULL CONSTRAINT DF_Payments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy       NVARCHAR(50)       NULL,
    CONSTRAINT PK_Payments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Payments_Code UNIQUE (Code),
    CONSTRAINT FK_Payments_Invoice FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices(Id),
    CONSTRAINT FK_Payments_Method FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(Id),
    CONSTRAINT CK_Payments_Amount CHECK (Amount > 0),
    CONSTRAINT CK_Payments_Status CHECK (Status IN (N'SUCCESS', N'FAILED', N'CANCELLED'))
);
CREATE INDEX IX_Payments_Invoice ON dbo.Payments(InvoiceId);
CREATE INDEX IX_Payments_Date ON dbo.Payments(PaymentDate);
END
GO

-- Bảng công nợ khách hàng (sổ chi tiết)
IF OBJECT_ID(N'dbo.CustomerDebtTransactions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.CustomerDebtTransactions
(
    Id              INT IDENTITY(1,1) NOT NULL,
    CustomerId      INT               NOT NULL,
    InvoiceId       INT               NULL,
    TransactionDate DATETIME2(0)      NOT NULL CONSTRAINT DF_CDT_Date DEFAULT SYSUTCDATETIME(),
    Type            NVARCHAR(20)      NOT NULL,
    DebitAmount     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_CDT_Debit DEFAULT 0,
    CreditAmount    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_CDT_Credit DEFAULT 0,
    BalanceAfter    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_CDT_Balance DEFAULT 0,
    Note            NVARCHAR(255)     NULL,
    CreatedBy       NVARCHAR(50)      NULL,
    CONSTRAINT PK_CustomerDebtTransactions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_CDT_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT FK_CDT_Invoice FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices(Id),
    CONSTRAINT CK_CDT_Type CHECK (Type IN (N'INVOICE', N'PAYMENT', N'ADJUST')),
    CONSTRAINT CK_CDT_Amount CHECK (DebitAmount >= 0 AND CreditAmount >= 0)
);
CREATE INDEX IX_CDT_Customer ON dbo.CustomerDebtTransactions(CustomerId);
CREATE INDEX IX_CDT_Date ON dbo.CustomerDebtTransactions(TransactionDate);
END
GO

-- Bảng lịch hẹn
IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Appointments
(
    Id              INT IDENTITY(1,1) NOT NULL,
    Code            NVARCHAR(20)      NOT NULL,
    CustomerId      INT               NOT NULL,
    VehicleId       INT               NULL,
    AppointmentDate DATETIME2(0)      NOT NULL,
    Reason          NVARCHAR(255)     NULL,
    Status          NVARCHAR(20)      NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT N'SCHEDULED',
    Note            NVARCHAR(255)     NULL,
    CreatedBy       NVARCHAR(50)      NULL,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Appointments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Appointments_Code UNIQUE (Code),
    CONSTRAINT FK_Appointments_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT FK_Appointments_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
    CONSTRAINT CK_Appointments_Status CHECK (Status IN (N'SCHEDULED', N'CONFIRMED', N'COMPLETED', N'CANCELLED'))
);
CREATE INDEX IX_Appointments_Date ON dbo.Appointments(AppointmentDate);
CREATE INDEX IX_Appointments_Customer ON dbo.Appointments(CustomerId);
END
GO

/* ==================================================================
   NHÓM 5: BẢO MẬT - QUYỀN, NGƯỜI DÙNG, PHÂN QUYỀN, PHIÊN ĐĂNG NHẬP
   ================================================================== */

-- Bảng vai trò
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Roles
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Code        NVARCHAR(20)      NOT NULL,
    Name        NVARCHAR(100)     NOT NULL,
    Description NVARCHAR(255)     NULL,
    IsSystem    BIT               NOT NULL CONSTRAINT DF_Roles_IsSystem DEFAULT 0,
    IsActive    BIT               NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT 1,
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Roles_Code UNIQUE (Code),
    CONSTRAINT UQ_Roles_Name UNIQUE (Name)
);
END
GO

-- Bảng quyền
IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Permissions
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Code        NVARCHAR(100)     NOT NULL,
    Name        NVARCHAR(100)     NOT NULL,
    Module      NVARCHAR(50)      NOT NULL,
    Description NVARCHAR(255)     NULL,
    CONSTRAINT PK_Permissions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Permissions_Code UNIQUE (Code)
);
CREATE INDEX IX_Permissions_Module ON dbo.Permissions(Module);
END
GO

-- Bảng phân quyền vai trò
IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.RolePermissions
(
    Id           INT IDENTITY(1,1) NOT NULL,
    RoleId       INT               NOT NULL,
    PermissionId INT               NOT NULL,
    CONSTRAINT PK_RolePermissions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_RolePermissions_Role_Perm UNIQUE (RoleId, PermissionId),
    CONSTRAINT FK_RolePermissions_Role FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles(Id) ON DELETE CASCADE,
    CONSTRAINT FK_RolePermissions_Perm FOREIGN KEY (PermissionId)
        REFERENCES dbo.Permissions(Id) ON DELETE CASCADE
);
END
GO

-- Bảng người dùng
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Users
(
    Id                INT IDENTITY(1,1)  NOT NULL,
    Username          NVARCHAR(50)       NOT NULL,
    PasswordHash      NVARCHAR(100)      NOT NULL,
    FullName          NVARCHAR(100)      NULL,
    Email             NVARCHAR(100)      NOT NULL,
    Phone             NVARCHAR(20)       NULL,
    RoleId            INT                NOT NULL,
    EmployeeId        INT                NULL,
    CustomerId        INT                NULL,
    AvatarPath        NVARCHAR(500)      NULL,
    IsActive          BIT                NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    IsLocked          BIT                NOT NULL CONSTRAINT DF_Users_IsLocked DEFAULT 0,
    FailedLoginCount  INT                NOT NULL CONSTRAINT DF_Users_FailedLogin DEFAULT 0,
    LockoutEnd        DATETIME2(0)       NULL,
    MustChangePassword BIT               NOT NULL CONSTRAINT DF_Users_MustChange DEFAULT 0,
    LastLoginAt       DATETIME2(0)       NULL,
    CreatedAt         DATETIME2(0)       NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt         DATETIME2(0)       NULL,
    UpdatedBy         NVARCHAR(50)       NULL,
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT UQ_Users_Phone UNIQUE (Phone),
    CONSTRAINT FK_Users_Role FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id),
    CONSTRAINT FK_Users_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id),
    CONSTRAINT FK_Users_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
);
CREATE INDEX IX_Users_Username ON dbo.Users(Username);
CREATE INDEX IX_Users_Email ON dbo.Users(Email);
CREATE INDEX IX_Users_Role ON dbo.Users(RoleId);
END
GO

-- Bảng phiên đăng nhập
IF OBJECT_ID(N'dbo.UserSessions', N'U') IS NULL
BEGIN
CREATE TABLE dbo.UserSessions
(
    Id            INT IDENTITY(1,1) NOT NULL,
    UserId        INT               NOT NULL,
    SessionToken  NVARCHAR(100)     NOT NULL,
    LoginAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_UserSessions_LoginAt DEFAULT SYSUTCDATETIME(),
    ExpiresAt     DATETIME2(0)      NOT NULL,
    IpAddress     NVARCHAR(50)      NULL,
    Device        NVARCHAR(255)     NULL,
    LogoutAt      DATETIME2(0)      NULL,
    CONSTRAINT PK_UserSessions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_UserSessions_Token UNIQUE (SessionToken),
    CONSTRAINT FK_UserSessions_User FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE CASCADE
);
CREATE INDEX IX_UserSessions_User ON dbo.UserSessions(UserId);
END
GO

-- Bảng mã OTP
IF OBJECT_ID(N'dbo.Otps', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Otps
(
    Id          INT IDENTITY(1,1)  NOT NULL,
    UserId      INT                NULL,
    Email       NVARCHAR(100)      NOT NULL,
    Phone       NVARCHAR(20)       NULL,
    OtpCode     NVARCHAR(10)       NOT NULL,
    Purpose     NVARCHAR(20)       NOT NULL,
    ExpiresAt   DATETIME2(0)       NOT NULL,
    IsUsed      BIT                NOT NULL CONSTRAINT DF_Otps_IsUsed DEFAULT 0,
    CreatedAt   DATETIME2(0)       NOT NULL CONSTRAINT DF_Otps_CreatedAt DEFAULT SYSUTCDATETIME(),
    UsedAt      DATETIME2(0)       NULL,
    CONSTRAINT PK_Otps PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Otps_User FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_Otps_Purpose CHECK (Purpose IN (N'REGISTER', N'RESET_PASSWORD', N'VERIFY'))
);
CREATE INDEX IX_Otps_Email_Purpose ON dbo.Otps(Email, Purpose);
CREATE INDEX IX_Otps_Code ON dbo.Otps(OtpCode);
END
GO

-- Bảng lịch sử mật khẩu (ngăn đặt lại mật khẩu cũ)
IF OBJECT_ID(N'dbo.PasswordHistories', N'U') IS NULL
BEGIN
CREATE TABLE dbo.PasswordHistories
(
    Id           INT IDENTITY(1,1) NOT NULL,
    UserId       INT               NOT NULL,
    PasswordHash NVARCHAR(100)     NOT NULL,
    ChangedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_PasswordHistories_ChangedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_PasswordHistories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_PasswordHistories_User FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE CASCADE
);
CREATE INDEX IX_PasswordHistories_User ON dbo.PasswordHistories(UserId);
END
GO

/* ==================================================================
   NHÓM 6: HỆ THỐNG - CẤU HÌNH, NHẬT KÝ, THÔNG BÁO, GARAGE, BACKUP
   ================================================================== */

-- Bảng cấu hình hệ thống
IF OBJECT_ID(N'dbo.SystemConfigs', N'U') IS NULL
BEGIN
CREATE TABLE dbo.SystemConfigs
(
    Id           INT IDENTITY(1,1) NOT NULL,
    ConfigKey    NVARCHAR(100)     NOT NULL,
    ConfigValue  NVARCHAR(MAX)     NULL,
    Description  NVARCHAR(255)     NULL,
    DataType     NVARCHAR(20)      NOT NULL CONSTRAINT DF_SystemConfigs_DataType DEFAULT N'STRING',
    IsEncrypted  BIT               NOT NULL CONSTRAINT DF_SystemConfigs_Encrypted DEFAULT 0,
    CONSTRAINT PK_SystemConfigs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_SystemConfigs_Key UNIQUE (ConfigKey)
);
END
GO

-- Bảng nhật ký hệ thống
IF OBJECT_ID(N'dbo.SystemLogs', N'U') IS NULL
BEGIN
CREATE TABLE dbo.SystemLogs
(
    Id         BIGINT IDENTITY(1,1) NOT NULL,
    UserId     INT                  NULL,
    Username   NVARCHAR(50)         NULL,
    Action     NVARCHAR(100)        NOT NULL,
    Module     NVARCHAR(50)         NULL,
    TableName  NVARCHAR(100)        NULL,
    RecordId   NVARCHAR(50)         NULL,
    OldValue   NVARCHAR(MAX)        NULL,
    NewValue   NVARCHAR(MAX)        NULL,
    IpAddress  NVARCHAR(50)         NULL,
    CreatedAt  DATETIME2(0)         NOT NULL CONSTRAINT DF_SystemLogs_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_SystemLogs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_SystemLogs_User FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
CREATE INDEX IX_SystemLogs_CreatedAt ON dbo.SystemLogs(CreatedAt);
CREATE INDEX IX_SystemLogs_User ON dbo.SystemLogs(UserId);
CREATE INDEX IX_SystemLogs_Action ON dbo.SystemLogs(Action);
CREATE INDEX IX_SystemLogs_Module ON dbo.SystemLogs(Module);
END
GO

-- Bảng thông báo
IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Notifications
(
    Id               BIGINT IDENTITY(1,1) NOT NULL,
    UserId           INT                  NULL,
    Title            NVARCHAR(200)        NOT NULL,
    Content          NVARCHAR(MAX)        NULL,
    NotificationType NVARCHAR(20)         NOT NULL CONSTRAINT DF_Notifications_Type DEFAULT N'INFO',
    IsRead           BIT                  NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT 0,
    ReadAt           DATETIME2(0)         NULL,
    LinkTo           NVARCHAR(200)        NULL,
    CreatedAt        DATETIME2(0)         NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Notifications PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Notifications_User FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_Notifications_Type CHECK (NotificationType IN (N'INFO', N'WARNING', N'SUCCESS', N'DANGER', N'EMAIL', N'SMS'))
);
CREATE INDEX IX_Notifications_User ON dbo.Notifications(UserId, IsRead);
CREATE INDEX IX_Notifications_CreatedAt ON dbo.Notifications(CreatedAt);
END
GO

-- Bảng thông tin gara
IF OBJECT_ID(N'dbo.GarageInfo', N'U') IS NULL
BEGIN
CREATE TABLE dbo.GarageInfo
(
    Id            INT IDENTITY(1,1) NOT NULL,
    Name          NVARCHAR(200)     NULL,
    Address       NVARCHAR(255)     NULL,
    Phone         NVARCHAR(20)      NULL,
    Hotline       NVARCHAR(20)      NULL,
    Email         NVARCHAR(100)     NULL,
    TaxCode       NVARCHAR(30)      NULL,
    Website       NVARCHAR(100)     NULL,
    Slogan        NVARCHAR(255)     NULL,
    LogoPath      NVARCHAR(500)     NULL,
    BankAccount   NVARCHAR(30)      NULL,
    BankName      NVARCHAR(100)     NULL,
    BankBranch    NVARCHAR(100)     NULL,
    InvoiceFooter NVARCHAR(255)     NULL,
    RegistrationNo NVARCHAR(50)     NULL,
    UpdatedAt     DATETIME2(0)      NULL,
    CONSTRAINT PK_GarageInfo PRIMARY KEY CLUSTERED (Id)
);
END
GO

-- Bảng lịch sử backup
IF OBJECT_ID(N'dbo.BackupLogs', N'U') IS NULL
BEGIN
CREATE TABLE dbo.BackupLogs
(
    Id           BIGINT IDENTITY(1,1) NOT NULL,
    BackupType   NVARCHAR(20)         NOT NULL,
    FilePath     NVARCHAR(500)        NOT NULL,
    DatabaseName NVARCHAR(100)        NOT NULL,
    SizeMB       DECIMAL(18,2)        NOT NULL CONSTRAINT DF_BackupLogs_Size DEFAULT 0,
    StartedAt    DATETIME2(0)         NOT NULL CONSTRAINT DF_BackupLogs_Started DEFAULT SYSUTCDATETIME(),
    FinishedAt   DATETIME2(0)         NULL,
    Status       NVARCHAR(20)         NOT NULL CONSTRAINT DF_BackupLogs_Status DEFAULT N'SUCCESS',
    Note         NVARCHAR(255)        NULL,
    CreatedBy    NVARCHAR(50)         NULL,
    CONSTRAINT PK_BackupLogs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_BackupLogs_Type CHECK (BackupType IN (N'FULL', N'DIFF')),
    CONSTRAINT CK_BackupLogs_Status CHECK (Status IN (N'SUCCESS', N'FAILED'))
);
END
GO

-- Bảng sinh mã tự động cho các nghiệp vụ
IF OBJECT_ID(N'dbo.Sequences', N'U') IS NULL
BEGIN
CREATE TABLE dbo.Sequences
(
    Id          INT IDENTITY(1,1) NOT NULL,
    SeqName     NVARCHAR(50)      NOT NULL,
    Prefix      NVARCHAR(10)      NOT NULL,
    CurrentValue INT              NOT NULL CONSTRAINT DF_Sequences_Current DEFAULT 0,
    MinLength   INT               NOT NULL CONSTRAINT DF_Sequences_MinLength DEFAULT 6,
    CONSTRAINT PK_Sequences PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Sequences_Name UNIQUE (SeqName)
);
END
GO

PRINT N'Hoàn tất tạo bảng. Số lượng bảng: 54.';
GO

/* -------------------------------------------------------------
   CÁC FOREIGN KEY BỔ SUNG (bảng tham chiếu được tạo sau)
   ------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ROSH_User')
    ALTER TABLE dbo.RepairOrderStatusHistory
        ADD CONSTRAINT FK_ROSH_User FOREIGN KEY (ChangedBy) REFERENCES dbo.Users(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Warehouses_Manager')
    ALTER TABLE dbo.Warehouses
        ADD CONSTRAINT FK_Warehouses_Manager FOREIGN KEY (ManagerId) REFERENCES dbo.Employees(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StockOutInvoices_Employee')
    ALTER TABLE dbo.StockOutInvoices
        ADD CONSTRAINT FK_StockOutInvoices_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id);
GO
