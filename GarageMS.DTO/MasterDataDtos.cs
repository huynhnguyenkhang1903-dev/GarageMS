using System;

namespace GarageMS.DTO
{
    // ============ HẠNG THÀNH VIÊN ============
    public class MembershipRank : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int MinPoints { get; set; }
        public decimal DiscountPercent { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ KHÁCH HÀNG ============
    public class Customer : AuditDto
    {
        public string Code { get; set; }
        public string FullName { get; set; }
        public string Gender { get; set; }
        public DateTime? Birthday { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string IdNumber { get; set; }
        public int? MembershipRankId { get; set; }
        public int Points { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal DebtAmount { get; set; }
        public string Note { get; set; }
        public bool IsActive { get; set; }

        // Phần mở rộng từ view
        public int? Age { get; set; }
        public string RankName { get; set; }
        public decimal RankDiscount { get; set; }
    }

    // ============ HÃNG XE / DÒNG XE ============
    public class VehicleBrand : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public bool IsActive { get; set; }
    }

    public class VehicleModel : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public string BodyType { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ XE ============
    public class Vehicle : AuditDto
    {
        public string PlateNumber { get; set; }
        public string VIN { get; set; }
        public string EngineNumber { get; set; }
        public string ChassisNumber { get; set; }
        public int? ModelId { get; set; }
        public string ModelName { get; set; }
        public int? BrandId { get; set; }
        public string BrandName { get; set; }
        public string Color { get; set; }
        public int? YearManufacture { get; set; }
        public int Mileage { get; set; }
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string FuelType { get; set; }
        public string Gearbox { get; set; }
        public string Note { get; set; }
        public bool IsActive { get; set; }
    }

    public class VehicleImage : BaseDto
    {
        public int VehicleId { get; set; }
        public string ImagePath { get; set; }
        public string Caption { get; set; }
        public int SortOrder { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    // ============ DỊCH VỤ ============
    public class ServiceCategory : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }

    public class Service : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public int DurationMinutes { get; set; }
        public string Description { get; set; }
        public int WarrantyMonths { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ PHỤ TÙNG ============
    public class PartCategory : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }

    public class Unit : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }
    }

    public class Supplier : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string ContactPerson { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string TaxCode { get; set; }
        public string Note { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    public class Part : BaseDto
    {
        public string Code { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int? UnitId { get; set; }
        public string UnitName { get; set; }
        public int? SupplierId { get; set; }
        public string SupplierName { get; set; }
        public decimal CostPrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal MinStock { get; set; }
        public string Location { get; set; }
        public int WarrantyMonths { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Tồn kho tổng (dùng trong danh sách)
        public decimal StockOnHand { get; set; }
    }
}
