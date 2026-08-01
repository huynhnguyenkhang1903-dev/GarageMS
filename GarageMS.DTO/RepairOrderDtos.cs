using System;

namespace GarageMS.DTO
{
    // ============ PHIẾU SỬA CHỮA ============
    public class RepairOrder : AuditDto
    {
        public string Code { get; set; }
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public int VehicleId { get; set; }
        public string PlateNumber { get; set; }
        public string VIN { get; set; }
        public string BrandName { get; set; }
        public string ModelName { get; set; }
        public int? AdvisorId { get; set; }
        public string AdvisorName { get; set; }
        public string Status { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public int? ReceivedOdometer { get; set; }
        public string FuelLevel { get; set; }
        public string Complaint { get; set; }
        public string Diagnosis { get; set; }
        public int? DiagnosisByEmployeeId { get; set; }
        public DateTime? DiagnosisDate { get; set; }
        public decimal EstimatedCost { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public bool IsUrgent { get; set; }
        public string Note { get; set; }
        public decimal TotalCost { get; set; }

        public string StatusDisplay { get { return RepairOrderStatus.Display(Status); } }

        public static class RepairOrderStatus
        {
            public const string New = "NEW";
            public const string Diagnosed = "DIAGNOSED";
            public const string Quoted = "QUOTED";
            public const string Approved = "APPROVED";
            public const string Assigned = "ASSIGNED";
            public const string InProgress = "IN_PROGRESS";
            public const string Completed = "COMPLETED";
            public const string Delivered = "DELIVERED";
            public const string Cancelled = "CANCELLED";

            public static string Display(string s)
            {
                switch (s)
                {
                    case New: return "Tiếp nhận";
                    case Diagnosed: return "Đã chẩn đoán";
                    case Quoted: return "Đã báo giá";
                    case Approved: return "Đã duyệt";
                    case Assigned: return "Đã giao việc";
                    case InProgress: return "Đang sửa";
                    case Completed: return "Hoàn thành";
                    case Delivered: return "Đã giao xe";
                    case Cancelled: return "Đã hủy";
                    default: return s;
                }
            }

            public static string CodeOf(string display)
            {
                switch (display)
                {
                    case "Tiếp nhận": return New;
                    case "Đã chẩn đoán": return Diagnosed;
                    case "Đã báo giá": return Quoted;
                    case "Đã duyệt": return Approved;
                    case "Đã giao việc": return Assigned;
                    case "Đang sửa": return InProgress;
                    case "Hoàn thành": return Completed;
                    case "Đã giao xe": return Delivered;
                    case "Đã hủy": return Cancelled;
                    default: return null;
                }
            }
        }
    }

    // ============ DỊCH VỤ TRONG PHIẾU ============
    public class RepairOrderService : BaseDto
    {
        public int RepairOrderId { get; set; }
        public int ServiceId { get; set; }
        public string ServiceCode { get; set; }
        public string ServiceName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public decimal Amount { get { return (Price - Discount) * Quantity; } }
        public string Status { get; set; }
        public int? AssignedToEmployeeId { get; set; }
        public string TechnicianName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Note { get; set; }
    }

    // ============ PHỤ TÙNG TRONG PHIẾU ============
    public class RepairOrderPart : BaseDto
    {
        public int RepairOrderId { get; set; }
        public int PartId { get; set; }
        public string PartCode { get; set; }
        public string PartName { get; set; }
        public decimal Quantity { get; set; }
        public decimal CostPrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Amount { get { return (SalePrice - Discount) * Quantity; } }
        public int? WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int? StockOutItemId { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public decimal StockAvailable { get; set; }
    }

    // ============ LỊCH SỬ TRẠNG THÁI ============
    public class RepairOrderStatusHistory : BaseDto
    {
        public int RepairOrderId { get; set; }
        public string RepairOrderCode { get; set; }
        public string FromStatus { get; set; }
        public string ToStatus { get; set; }
        public string FromStatusDisplay { get { return RepairOrder.RepairOrderStatus.Display(FromStatus); } }
        public string ToStatusDisplay { get { return RepairOrder.RepairOrderStatus.Display(ToStatus); } }
        public int? ChangedBy { get; set; }
        public string ChangedByName { get; set; }
        public DateTime? ChangedAt { get; set; }
        public string Note { get; set; }
    }

    // ============ GIAO VIỆC / TIẾN ĐỘ ============
    public class Assignment : BaseDto
    {
        public int RepairOrderId { get; set; }
        public string RepairOrderCode { get; set; }
        public int? ServiceId { get; set; }
        public string ServiceName { get; set; }
        public int TechnicianId { get; set; }
        public string TechnicianName { get; set; }
        public string TaskName { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public int ProgressPercent { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public string Note { get; set; }

        public string StatusDisplay
        {
            get
            {
                switch (Status)
                {
                    case "ASSIGNED": return "Đã giao";
                    case "IN_PROGRESS": return "Đang thực hiện";
                    case "BLOCKED": return "Vướng mắc";
                    case "COMPLETED": return "Hoàn thành";
                    default: return Status;
                }
            }
        }
    }
}
