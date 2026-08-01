using System;
using System.Collections.Generic;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// DashboardService - Nghiệp vụ thống kê tổng quan và biểu đồ.
    /// </summary>
    public class DashboardService
    {
        private readonly DashboardDal _dal = new DashboardDal();

        public DashboardStats GetStats() => _dal.GetStats();

        public List<ChartPoint> GetInvoiceByStatus() => _dal.GetInvoiceByStatus();

        public List<ChartPoint> GetRepairOrderByStatus() => _dal.GetRepairOrderByStatus();

        public List<ChartPoint> GetRevenueDaily(int days = 30) => _dal.GetRevenueDaily(days);

        public List<ChartSeries> GetRevenueByMonth(int? year = null) => _dal.GetRevenueByMonth(year);

        public List<ChartPoint> GetRevenueByPaymentMethod(DateTime? from = null, DateTime? to = null)
            => _dal.GetRevenueByPaymentMethod(from, to);

        public List<TopItem> GetTopCustomers(DateTime from, DateTime to, int top = 10) => _dal.GetTopCustomers(from, to, top);
        public List<TopItem> GetTopServices(DateTime from, DateTime to, int top = 10) => _dal.GetTopServices(from, to, top);
        public List<TopItem> GetTopParts(DateTime from, DateTime to, int top = 10) => _dal.GetTopParts(from, to, top);
        public List<TopItem> GetTopTechnicians(DateTime from, DateTime to, int top = 10) => _dal.GetTopTechnicians(from, to, top);
    }
}
