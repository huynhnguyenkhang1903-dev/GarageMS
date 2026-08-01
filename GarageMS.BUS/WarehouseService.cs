using System;
using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// WarehouseService - Nghiệp vụ kho: nhập, xuất, kiểm kho, điều chỉnh tồn, nhật ký.
    /// </summary>
    public class WarehouseService
    {
        private readonly WarehouseDal _dal = new WarehouseDal();

        public List<Warehouse> GetWarehouses(bool activeOnly = true) => _dal.GetAllWarehouses(activeOnly);

        public OperationResult SaveWarehouse(Warehouse w)
        {
            if (string.IsNullOrWhiteSpace(w.Code) || string.IsNullOrWhiteSpace(w.Name))
                return OperationResult.Fail("Mã và tên kho là bắt buộc.");
            try
            {
                var id = _dal.SaveWarehouse(w);
                return OperationResult.Ok("Đã lưu kho.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== NHẬP KHO ====================

        public List<StockInvoice> SearchStockIn(string keyword = null, string status = null)
            => _dal.SearchStockIn(keyword, status);

        public StockInvoice GetStockIn(int id) => _dal.GetStockIn(id);

        public List<StockInvoiceItem> GetStockInItems(int id) => _dal.GetStockInItems(id);

        public OperationResult CreateStockIn(int warehouseId, int? supplierId, string note,
                                             List<StockInvoiceItem> items)
        {
            if (warehouseId <= 0) return OperationResult.Fail("Vui lòng chọn kho.");
            if (items == null || items.Count == 0) return OperationResult.Fail("Chưa có dòng phụ tùng nào.");
            if (string.IsNullOrEmpty(note)) note = "Nhập kho thủ công";

            try
            {
                var id = _dal.CreateStockIn(warehouseId, supplierId, note, SessionContext.CurrentUsername);
                foreach (var it in items)
                    _dal.AddStockInItem(id, it.PartId, it.Quantity, it.CostPrice);
                DbHelper.Log("STOCKIN", "Warehouse", "StockInvoices", id.ToString());
                return OperationResult.Ok("Đã tạo phiếu nhập kho.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult CancelStockIn(int id)
        {
            try
            {
                _dal.CancelStockIn(id, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã hủy phiếu nhập. Tồn kho được hoàn trả.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== XUẤT KHO ====================

        public List<StockOutInvoice> SearchStockOut(string keyword = null, string status = null)
            => _dal.SearchStockOut(keyword, status);

        public StockOutInvoice GetStockOut(int id) => _dal.GetStockOut(id);

        public List<StockOutInvoiceItem> GetStockOutItems(int id) => _dal.GetStockOutItems(id);

        public OperationResult CreateStockOut(int warehouseId, int? employeeId, string reason,
                                              string referenceCode, string note, List<StockOutInvoiceItem> items)
        {
            if (warehouseId <= 0) return OperationResult.Fail("Vui lòng chọn kho.");
            if (items == null || items.Count == 0) return OperationResult.Fail("Chưa có dòng phụ tùng nào.");
            if (string.IsNullOrEmpty(reason)) reason = "SALE";
            if (string.IsNullOrEmpty(note)) note = "Xuất kho thủ công";

            try
            {
                var id = _dal.CreateStockOut(warehouseId, employeeId, reason, referenceCode,
                    note, SessionContext.CurrentUsername, items);
                DbHelper.Log("STOCKOUT", "Warehouse", "StockOutInvoices", id.ToString());
                return OperationResult.Ok("Đã tạo phiếu xuất kho.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult CancelStockOut(int id)
        {
            try
            {
                _dal.CancelStockOut(id, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã hủy phiếu xuất. Tồn kho được hoàn trả.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== KIỂM KHO ====================

        public List<InventoryCount> SearchInventoryCounts(string status = null) => _dal.SearchInventoryCounts(status);

        public InventoryCount GetInventoryCount(int id) => _dal.GetInventoryCount(id);

        public List<InventoryCountItem> GetInventoryCountItems(int id) => _dal.GetInventoryCountItems(id);

        public OperationResult CreateInventoryCount(int warehouseId, string note)
        {
            if (warehouseId <= 0) return OperationResult.Fail("Vui lòng chọn kho.");
            try
            {
                var id = _dal.CreateInventoryCount(warehouseId, note, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã tạo phiếu kiểm kho.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult UpdateCountItem(int countItemId, decimal actualQuantity)
        {
            if (actualQuantity < 0) return OperationResult.Fail("Số lượng không được âm.");
            try
            {
                _dal.UpdateCountItem(countItemId, actualQuantity);
                return OperationResult.Ok();
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult CompleteInventoryCount(int countId)
        {
            try
            {
                _dal.CompleteInventoryCount(countId, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã hoàn tất kiểm kho và cập nhật tồn.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== ĐIỀU CHỈNH TỒN ====================

        public OperationResult AdjustInventory(int partId, int warehouseId, decimal newQuantity, string reason)
        {
            if (partId <= 0 || warehouseId <= 0) return OperationResult.Fail("Vui lòng chọn phụ tùng và kho.");
            if (newQuantity < 0) return OperationResult.Fail("Tồn mới không được âm.");
            if (string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("Vui lòng nhập lý do điều chỉnh.");

            try
            {
                _dal.AdjustInventory(partId, warehouseId, newQuantity, reason, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã điều chỉnh tồn kho.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public List<InventoryAdjustment> GetAdjustments(string keyword = null) => _dal.GetAdjustments(keyword);

        // ==================== NHẬT KÝ KHO ====================

        public List<StockLog> GetStockLogs(int? partId = null, DateTime? from = null, DateTime? to = null)
            => _dal.GetStockLogs(partId, from, to);
    }
}
