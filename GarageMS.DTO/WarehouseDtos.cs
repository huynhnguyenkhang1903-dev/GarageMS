using System;

namespace GarageMS.DTO
{
    // ============ KHO ============
    public class Warehouse : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public int? ManagerId { get; set; }
        public bool IsActive { get; set; }
    }

    public class PartStock : BaseDto
    {
        public int PartId { get; set; }
        public int WarehouseId { get; set; }
        public decimal Quantity { get; set; }
    }

    // ============ PHIẾU NHẬP KHO ============
    public class StockInvoice : BaseDto
    {
        public string Code { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int? SupplierId { get; set; }
        public string SupplierName { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string CancelledBy { get; set; }
    }

    public class StockInvoiceItem : BaseDto
    {
        public int StockInvoiceId { get; set; }
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public decimal Quantity { get; set; }
        public decimal CostPrice { get; set; }
        public decimal TotalAmount { get { return Quantity * CostPrice; } }
        public DateTime? ExpiryDate { get; set; }
    }

    // ============ PHIẾU XUẤT KHO ============
    public class StockOutInvoice : BaseDto
    {
        public string Code { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int? EmployeeId { get; set; }
        public string Reason { get; set; }
        public string ReasonDisplay { get { return GetReasonDisplay(Reason); } }
        public string ReferenceCode { get; set; }
        public string Note { get; set; }
        public string Status { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string CancelledBy { get; set; }

        public static string GetReasonDisplay(string reason)
        {
            switch (reason)
            {
                case "REPAIR": return "Xuất sửa chữa";
                case "SALE": return "Bán hàng";
                case "RETURN_SUPPLIER": return "Trả nhà cung cấp";
                case "WASTE": return "Thanh lý / Hỏng";
                case "TRANSFER": return "Chuyển kho";
                default: return reason;
            }
        }
    }

    public class StockOutInvoiceItem : BaseDto
    {
        public int StockOutInvoiceId { get; set; }
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public decimal Quantity { get; set; }
        public decimal SalePrice { get; set; }
        public decimal TotalAmount { get { return Quantity * SalePrice; } }
    }

    // ============ KIỂM KHO ============
    public class InventoryCount : BaseDto
    {
        public string Code { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public DateTime? CountDate { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string CompletedBy { get; set; }
    }

    public class InventoryCountItem : BaseDto
    {
        public int InventoryCountId { get; set; }
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public decimal SystemQuantity { get; set; }
        public decimal? ActualQuantity { get; set; }
        public decimal? Difference { get; set; }
    }

    // ============ ĐIỀU CHỈNH TỒN ============
    public class InventoryAdjustment : BaseDto
    {
        public string Code { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public string Reason { get; set; }
        public decimal OldQuantity { get; set; }
        public decimal NewQuantity { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
    }

    // ============ NHẬT KÝ KHO ============
    public class StockLog : BaseDto
    {
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public string ChangeType { get; set; }
        public string ChangeTypeDisplay
        {
            get
            {
                switch (ChangeType)
                {
                    case "IN": return "Nhập";
                    case "OUT": return "Xuất";
                    case "ADJUST": return "Điều chỉnh";
                    case "COUNT_CORRECT": return "Kiểm kê";
                    default: return ChangeType;
                }
            }
        }
        public string ReferenceCode { get; set; }
        public decimal QuantityChange { get; set; }
        public decimal QuantityBefore { get; set; }
        public decimal QuantityAfter { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
    }
}
