using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using GarageMS.Common.Reports;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// ReportService - Nghiệp vụ báo cáo + xuất Excel/PDF.
    /// </summary>
    public class ReportService
    {
        private readonly ReportDal _dal = new ReportDal();

        public List<ReportRow> GetRevenue(DateTime from, DateTime to) => _dal.GetRevenue(from, to);

        public ProfitReport GetProfitSummary(DateTime from, DateTime to) => _dal.GetProfitSummary(from, to);

        public List<ReportRow> GetProfitDaily(DateTime from, DateTime to) => _dal.GetProfitDaily(from, to);

        public List<ReportRow> GetStock(int? warehouseId = null, bool onlyLowStock = false) => _dal.GetStock(warehouseId, onlyLowStock);

        public List<ReportRow> GetCustomerDebt() => _dal.GetCustomerDebt();

        public List<ReportRow> GetAttendance(DateTime from, DateTime to) => _dal.GetAttendance(from, to);

        public List<ReportRow> GetSalary(int? periodId = null) => _dal.GetSalary(periodId);

        // ==================== XUẤT FILE ====================

        /// <summary>
        /// Xuất danh sách dòng báo cáo ra Excel. Trả về (thành công, đường dẫn/ghi chú).
        /// </summary>
        public OperationResult ExportExcel(IEnumerable<ReportRow> rows, string filePath, string title)
        {
            var table = ToDataTable(rows, title);
            var ok = ExcelExporter.ExportToExcel(table, filePath, out var error, title);
            return ok ? OperationResult.Ok("Đã xuất file: " + filePath) : OperationResult.Fail(error);
        }

        public OperationResult ExportExcel(DataTable table, string filePath, string sheetName)
        {
            var ok = ExcelExporter.ExportToExcel(table, filePath, out var error, sheetName);
            return ok ? OperationResult.Ok("Đã xuất file: " + filePath) : OperationResult.Fail(error);
        }

        /// <summary>
        /// Xuất danh sách dòng báo cáo ra PDF.
        /// </summary>
        public OperationResult ExportPdf(IEnumerable<ReportRow> rows, string filePath, string title)
        {
            var table = ToDataTable(rows, title);
            var ok = PdfExporter.ExportTable(table, filePath, title, out var error);
            return ok ? OperationResult.Ok("Đã xuất file: " + filePath) : OperationResult.Fail(error);
        }

        public OperationResult ExportPdf(DataTable table, string filePath, string title)
        {
            var ok = PdfExporter.ExportTable(table, filePath, title, out var error);
            return ok ? OperationResult.Ok("Đã xuất file: " + filePath) : OperationResult.Fail(error);
        }

        // ==================== CHUYỂN ĐỔI ====================

        private static DataTable ToDataTable(IEnumerable<ReportRow> rows, string title)
        {
            var table = new DataTable(title);
            table.Columns.Add("Ngày", typeof(DateTime));
            table.Columns.Add("Mã", typeof(string));
            table.Columns.Add("Khách hàng", typeof(string));
            table.Columns.Add("Biển số / SĐT", typeof(string));
            table.Columns.Add("Loại", typeof(string));
            table.Columns.Add("Doanh thu DV", typeof(decimal));
            table.Columns.Add("Doanh thu PT", typeof(decimal));
            table.Columns.Add("Tổng doanh thu", typeof(decimal));
            table.Columns.Add("Lợi nhuận", typeof(decimal));
            table.Columns.Add("Tạm tính", typeof(decimal));
            table.Columns.Add("Chiết khấu", typeof(decimal));
            table.Columns.Add("Thuế", typeof(decimal));
            table.Columns.Add("Tổng cộng", typeof(decimal));
            table.Columns.Add("Đã trả", typeof(decimal));
            table.Columns.Add("Còn nợ", typeof(decimal));
            table.Columns.Add("Trạng thái", typeof(string));

            foreach (var r in rows)
            {
                table.Rows.Add(r.Date, r.Code, r.CustomerName, r.PlateNumber, r.Category,
                    r.ServiceRevenue, r.PartRevenue, r.TotalRevenue, r.TotalProfit,
                    r.SubTotal, r.DiscountAmount, r.TaxAmount, r.TotalAmount,
                    r.PaidAmount, r.DebtAmount, r.Status);
            }
            return table;
        }
    }
}
