using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// DashboardDal - Thống kê tổng quan, biểu đồ, top.
    /// </summary>
    public class DashboardDal : BaseRepository
    {
        /// <summary>
        /// Lấy các chỉ số tổng quan (result set đầu của sp_DashboardStats).
        /// </summary>
        public DashboardStats GetStats()
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_DashboardStats");
            if (dt.Rows.Count == 0) return new DashboardStats();
            var r = dt.Rows[0];
            var s = new DashboardStats
            {
                RevenueToday = ToDecimal(r["RevenueToday"]) ?? 0,
                RevenueMonth = ToDecimal(r["RevenueMonth"]) ?? 0,
                RevenueYear = ToDecimal(r["RevenueYear"]) ?? 0,
                InvoiceToday = ToInt(r["InvoiceToday"]) ?? 0,
                TotalCustomers = ToInt(r["TotalCustomers"]) ?? 0,
                TotalVehicles = ToInt(r["TotalVehicles"]) ?? 0,
                TotalServices = ToInt(r["TotalServices"]) ?? 0,
                TotalParts = ToInt(r["TotalParts"]) ?? 0,
                TotalEmployees = ToInt(r["TotalEmployees"]) ?? 0,
                VehiclesInRepair = ToInt(r["VehiclesInRepair"]) ?? 0,
                VehiclesWaiting = ToInt(r["VehiclesWaiting"]) ?? 0,
                VehiclesCompleted = ToInt(r["VehiclesCompleted"]) ?? 0,
                VehiclesDelivered = ToInt(r["VehiclesDelivered"]) ?? 0,
                LowStockCount = ToInt(r["LowStockCount"]) ?? 0,
                TotalDebt = ToDecimal(r["TotalDebt"]) ?? 0
            };
            return s;
        }

        /// <summary>
        /// Tổng hóa đơn theo trạng thái (result set 2).
        /// </summary>
        public List<ChartPoint> GetInvoiceByStatus()
        {
            var ds = DbHelper.ExecuteProcDataSet("sp_DashboardStats");
            return MapStatusBreakdown(ds.Tables.Count > 1 ? ds.Tables[1] : null);
        }

        /// <summary>
        /// Xe theo trạng thái phiếu sửa chữa (result set 3).
        /// </summary>
        public List<ChartPoint> GetRepairOrderByStatus()
        {
            var ds = DbHelper.ExecuteProcDataSet("sp_DashboardStats");
            return MapStatusBreakdown(ds.Tables.Count > 2 ? ds.Tables[2] : null);
        }

        private static List<ChartPoint> MapStatusBreakdown(System.Data.DataTable dt)
        {
            var list = new List<ChartPoint>();
            if (dt == null) return list;
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new ChartPoint { Label = r["Status"] as string, Value = ToDecimal(r["Total"]) ?? 0 });
            return list;
        }

        // ==================== DOANH THU ====================

        public List<ChartPoint> GetRevenueDaily(int days = 30)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_RevenueDaily", P("@Days", days));
            var list = new List<ChartPoint>();
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new ChartPoint
                {
                    Label = ToStr(r["Date"]),
                    Value = ToDecimal(r["Revenue"]) ?? 0
                });
            return list;
        }

        public List<ChartSeries> GetRevenueByMonth(int? year = null)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_RevenueByMonth", P("@Year", year));
            var series = new List<ChartSeries>
            {
                new ChartSeries { Name = "Doanh thu" },
                new ChartSeries { Name = "Dịch vụ" },
                new ChartSeries { Name = "Phụ tùng" }
            };
            foreach (System.Data.DataRow r in dt.Rows)
            {
                var label = "Tháng " + r["Month"];
                series[0].Points.Add(new ChartPoint { Label = label, Value = ToDecimal(r["Revenue"]) ?? 0 });
                series[1].Points.Add(new ChartPoint { Label = label, Value = ToDecimal(r["ServiceRevenue"]) ?? 0 });
                series[2].Points.Add(new ChartPoint { Label = label, Value = ToDecimal(r["PartRevenue"]) ?? 0 });
            }
            return series;
        }

        public List<ChartPoint> GetRevenueByPaymentMethod(System.DateTime? from = null, System.DateTime? to = null)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_RevenueByPaymentMethod",
                P("@From", from), P("@To", to));
            var list = new List<ChartPoint>();
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new ChartPoint { Label = ToStr(r["PaymentMethod"]), Value = ToDecimal(r["Total"]) ?? 0 });
            return list;
        }

        // ==================== TOP ====================

        public List<TopItem> GetTopCustomers(System.DateTime from, System.DateTime to, int top = 10)
        {
            return MapTop("sp_TopCustomers", from, to, top);
        }

        public List<TopItem> GetTopServices(System.DateTime from, System.DateTime to, int top = 10)
        {
            return MapTop("sp_TopServices", from, to, top);
        }

        public List<TopItem> GetTopParts(System.DateTime from, System.DateTime to, int top = 10)
        {
            return MapTop("sp_TopParts", from, to, top);
        }

        public List<TopItem> GetTopTechnicians(System.DateTime from, System.DateTime to, int top = 10)
        {
            return MapTop("sp_TopTechnicians", from, to, top);
        }

        private static List<TopItem> MapTop(string procName, System.DateTime from, System.DateTime to, int top)
        {
            var dt = DbHelper.ExecuteProcDataTable(procName,
                new System.Data.SqlClient.SqlParameter("@From", from),
                new System.Data.SqlClient.SqlParameter("@To", to),
                new System.Data.SqlClient.SqlParameter("@Top", top));
            var list = new List<TopItem>();
            foreach (System.Data.DataRow r in dt.Rows)
            {
                var item = new TopItem
                {
                    Id = ToInt(r["Id"]) ?? 0,
                    Code = ToStr(r["Code"]),
                    Name = dt.Columns.Contains("FullName") ? ToStr(r["FullName"]) : ToStr(r["Name"])
                };
                if (dt.Columns.Contains("Phone")) item.Extra = ToStr(r["Phone"]);
                if (dt.Columns.Contains("PlateNumber")) item.Extra = ToStr(r["PlateNumber"]);
                if (dt.Columns.Contains("TotalQty")) item.Count = ToInt(r["TotalQty"]) ?? 0;
                if (dt.Columns.Contains("InvoiceCount")) item.Count = ToInt(r["InvoiceCount"]) ?? 0;
                if (dt.Columns.Contains("RepairOrderCount")) item.Count = ToInt(r["RepairOrderCount"]) ?? 0;
                if (dt.Columns.Contains("CompletedCount")) item.Count = ToInt(r["CompletedCount"]) ?? 0;
                if (dt.Columns.Contains("Revenue")) item.Value = ToDecimal(r["Revenue"]) ?? 0;
                else if (dt.Columns.Contains("Total")) item.Value = ToDecimal(r["Total"]) ?? 0;
                list.Add(item);
            }
            return list;
        }
    }
}
