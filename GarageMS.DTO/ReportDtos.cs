using System;

namespace GarageMS.DTO
{
    // ============ THỐNG KÊ DASHBOARD ============
    public class DashboardStats
    {
        public decimal RevenueToday { get; set; }
        public decimal RevenueMonth { get; set; }
        public decimal RevenueYear { get; set; }
        public int InvoiceToday { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalVehicles { get; set; }
        public int TotalServices { get; set; }
        public int TotalParts { get; set; }
        public int TotalEmployees { get; set; }
        public int VehiclesInRepair { get; set; }
        public int VehiclesWaiting { get; set; }
        public int VehiclesCompleted { get; set; }
        public int VehiclesDelivered { get; set; }
        public int LowStockCount { get; set; }
        public decimal TotalDebt { get; set; }
    }

    // ============ ĐIỂM BIỂU ĐỒ ============
    public class ChartPoint
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
    }

    public class ChartSeries
    {
        public string Name { get; set; }
        public System.Collections.Generic.List<ChartPoint> Points { get; set; } = new System.Collections.Generic.List<ChartPoint>();
    }

    // ============ TOP (THỐNG KÊ) ============
    public class TopItem
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Extra { get; set; }
        public int Count { get; set; }
        public decimal Value { get; set; }
    }

    // ============ BÁO CÁO LỢI NHUẬN ============
    public class ProfitReport
    {
        public decimal ServiceRevenue { get; set; }
        public decimal ServiceProfit { get; set; }
        public decimal PartRevenue { get; set; }
        public decimal PartProfit { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }
    }

    // ============ DÒNG BÁO CÁO TỔNG QUÁT (dùng xuất Excel/PDF) ============
    public class ReportRow
    {
        public DateTime? Date { get; set; }
        public string Code { get; set; }
        public string CustomerName { get; set; }
        public string PlateNumber { get; set; }
        public string Category { get; set; }
        public decimal ServiceRevenue { get; set; }
        public decimal PartRevenue { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DebtAmount { get; set; }
        public string Status { get; set; }
    }

    // ============ KẾT QUẢ TRẢ VỀ ============
    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int? Id { get; set; }
        public string Code { get; set; }

        public static OperationResult Ok(string message = "", int? id = null, string code = null)
        {
            return new OperationResult { Success = true, Message = message, Id = id, Code = code };
        }

        public static OperationResult Fail(string message)
        {
            return new OperationResult { Success = false, Message = message };
        }
    }
}
