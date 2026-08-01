using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// ReportDal - Dữ liệu báo cáo (doanh thu, lợi nhuận, tồn kho, công nợ, chấm công, lương).
    /// </summary>
    public class ReportDal : BaseRepository
    {
        public List<ReportRow> GetRevenue(System.DateTime from, System.DateTime to)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_ReportRevenue",
                P("@From", from), P("@To", to));
            var list = new List<ReportRow>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                list.Add(new ReportRow
                {
                    Date = r["Date"] as System.DateTime?,
                    Code = ToStr(r["Code"]),
                    CustomerName = ToStr(r["CustomerName"]),
                    PlateNumber = ToStr(r["PlateNumber"]),
                    SubTotal = ToDecimal(r["SubTotal"]) ?? 0,
                    DiscountAmount = ToDecimal(r["DiscountAmount"]) ?? 0,
                    TaxAmount = ToDecimal(r["TaxAmount"]) ?? 0,
                    TotalAmount = ToDecimal(r["TotalAmount"]) ?? 0,
                    PaidAmount = ToDecimal(r["PaidAmount"]) ?? 0,
                    DebtAmount = ToDecimal(r["DebtAmount"]) ?? 0,
                    Status = ToStr(r["Status"]),
                    Category = ToStr(r["CreatedBy"])
                });
            }
            return list;
        }

        /// <summary>
        /// Báo cáo lợi nhuận: result set 1 = tổng hợp, result set 2 = chi tiết theo ngày.
        /// </summary>
        public ProfitReport GetProfitSummary(System.DateTime from, System.DateTime to)
        {
            var ds = DbHelper.ExecuteProcDataSet("sp_ReportProfit", P("@From", from), P("@To", to));
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return new ProfitReport();
            var r = ds.Tables[0].Rows[0];
            return new ProfitReport
            {
                ServiceRevenue = ToDecimal(r["ServiceRevenue"]) ?? 0,
                ServiceProfit = ToDecimal(r["ServiceProfit"]) ?? 0,
                PartRevenue = ToDecimal(r["PartRevenue"]) ?? 0,
                PartProfit = ToDecimal(r["PartProfit"]) ?? 0,
                TotalRevenue = ToDecimal(r["TotalRevenue"]) ?? 0,
                TotalProfit = ToDecimal(r["TotalProfit"]) ?? 0
            };
        }

        public List<ReportRow> GetProfitDaily(System.DateTime from, System.DateTime to)
        {
            var ds = DbHelper.ExecuteProcDataSet("sp_ReportProfit", P("@From", from), P("@To", to));
            var list = new List<ReportRow>();
            if (ds.Tables.Count < 2) return list;
            foreach (System.Data.DataRow r in ds.Tables[1].Rows)
            {
                list.Add(new ReportRow
                {
                    Date = r["Date"] as System.DateTime?,
                    ServiceRevenue = ToDecimal(r["ServiceRevenue"]) ?? 0,
                    PartRevenue = ToDecimal(r["PartRevenue"]) ?? 0,
                    TotalRevenue = ToDecimal(r["TotalRevenue"]) ?? 0,
                    TotalProfit = ToDecimal(r["TotalProfit"]) ?? 0
                });
            }
            return list;
        }

        public List<ReportRow> GetStock(int? warehouseId = null, bool onlyLowStock = false)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_ReportStock",
                P("@WarehouseId", warehouseId), P("@OnlyLowStock", onlyLowStock));
            var list = new List<ReportRow>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                list.Add(new ReportRow
                {
                    Code = ToStr(r["Code"]),
                    Category = ToStr(r["CategoryName"]),
                    CustomerName = ToStr(r["Name"]),
                    TotalRevenue = ToDecimal(r["StockOnHand"]) ?? 0,
                    TotalProfit = ToDecimal(r["InventoryValue"]) ?? 0
                });
            }
            return list;
        }

        public List<ReportRow> GetCustomerDebt()
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_ReportCustomerDebt");
            var list = new List<ReportRow>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                list.Add(new ReportRow
                {
                    Code = ToStr(r["Code"]),
                    CustomerName = ToStr(r["FullName"]),
                    PlateNumber = ToStr(r["Phone"]),
                    Category = ToStr(r["RankName"]),
                    TotalRevenue = ToDecimal(r["DebtAmount"]) ?? 0
                });
            }
            return list;
        }

        public List<ReportRow> GetAttendance(System.DateTime from, System.DateTime to)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_ReportAttendance",
                P("@From", from), P("@To", to));
            var list = new List<ReportRow>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                list.Add(new ReportRow
                {
                    Code = ToStr(r["EmployeeCode"]),
                    CustomerName = ToStr(r["FullName"]),
                    Category = ToStr(r["DepartmentName"]),
                    DiscountAmount = ToDecimal(r["TotalDays"]) ?? 0,
                    TaxAmount = ToDecimal(r["AbsentDays"]) ?? 0,
                    SubTotal = ToDecimal(r["LateDays"]) ?? 0,
                    PaidAmount = ToDecimal(r["EarlyLeaveDays"]) ?? 0,
                    TotalAmount = ToDecimal(r["TotalHours"]) ?? 0
                });
            }
            return list;
        }

        public List<ReportRow> GetSalary(int? periodId = null)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_ReportSalary", P("@PeriodId", periodId));
            var list = new List<ReportRow>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                list.Add(new ReportRow
                {
                    Code = ToStr(r["EmployeeCode"]),
                    CustomerName = ToStr(r["FullName"]),
                    Category = ToStr(r["DepartmentName"]),
                    Date = r["PeriodName"] as System.DateTime?,
                    TotalRevenue = ToDecimal(r["BaseSalary"]) ?? 0,
                    TotalProfit = ToDecimal(r["NetSalary"]) ?? 0,
                    DiscountAmount = ToDecimal(r["OvertimeHours"]) ?? 0,
                    TaxAmount = ToDecimal(r["OvertimePay"]) ?? 0,
                    SubTotal = ToDecimal(r["BonusAmount"]) ?? 0,
                    PaidAmount = ToDecimal(r["FineAmount"]) ?? 0,
                    DebtAmount = ToDecimal(r["SocialInsurance"]) ?? 0,
                    Status = ToStr(r["Status"])
                });
            }
            return list;
        }
    }
}
