using System;

namespace GarageMS.DTO
{
    // ============ HÓA ĐƠN ============
    public class Invoice : BaseDto
    {
        public string Code { get; set; }
        public int? RepairOrderId { get; set; }
        public string RepairOrderCode { get; set; }
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public int? VehicleId { get; set; }
        public string PlateNumber { get; set; }
        public string ModelName { get; set; }
        public string BrandName { get; set; }
        public DateTime? InvoiceDate { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DebtAmount { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; }

        public string StatusDisplay
        {
            get
            {
                switch (Status)
                {
                    case "UNPAID": return "Chưa thanh toán";
                    case "PARTIAL": return "Thanh toán một phần";
                    case "PAID": return "Đã thanh toán";
                    case "VOID": return "Đã hủy";
                    default: return Status;
                }
            }
        }
    }

    public class InvoiceItem : BaseDto
    {
        public int InvoiceId { get; set; }
        public string InvoiceCode { get; set; }
        public string ItemType { get; set; }
        public string ItemTypeDisplay { get { return ItemType == "SERVICE" ? "Dịch vụ" : "Phụ tùng"; } }
        public int? ServiceId { get; set; }
        public int? PartId { get; set; }
        public string Name { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Amount { get; set; }
        public int? RepairOrderServiceId { get; set; }
        public int? RepairOrderPartId { get; set; }
    }

    // ============ PHƯƠNG THỨC THANH TOÁN ============
    public class PaymentMethod : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ THANH TOÁN ============
    public class Payment : BaseDto
    {
        public string Code { get; set; }
        public int InvoiceId { get; set; }
        public string InvoiceCode { get; set; }
        public string CustomerName { get; set; }
        public int PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; }
        public decimal Amount { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string Reference { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
    }

    // ============ CÔNG NỢ ============
    public class CustomerDebtTransaction : BaseDto
    {
        public int CustomerId { get; set; }
        public int? InvoiceId { get; set; }
        public DateTime? TransactionDate { get; set; }
        public string Type { get; set; }
        public string TypeDisplay
        {
            get
            {
                switch (Type)
                {
                    case "INVOICE": return "Hóa đơn";
                    case "PAYMENT": return "Thanh toán";
                    case "ADJUST": return "Điều chỉnh";
                    default: return Type;
                }
            }
        }
        public decimal DebitAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public decimal BalanceAfter { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
    }

    // ============ LỊCH HẸN ============
    public class Appointment : BaseDto
    {
        public string Code { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public int? VehicleId { get; set; }
        public string PlateNumber { get; set; }
        public DateTime? AppointmentDate { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CreatedAt { get; set; }
    }
}
