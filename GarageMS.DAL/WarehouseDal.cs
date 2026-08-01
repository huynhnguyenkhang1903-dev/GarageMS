using System.Collections.Generic;
using System.Data;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// WarehouseDal - Kho, nhập/xuất/kiểm kê/điều chỉnh tồn, nhật ký kho.
    /// </summary>
    public class WarehouseDal : BaseRepository
    {
        // ==================== KHO ====================

        public List<Warehouse> GetAllWarehouses(bool activeOnly = true)
        {
            return QueryList<Warehouse>(
                "SELECT * FROM dbo.Warehouses " + (activeOnly ? "WHERE IsActive=1 " : "") + "ORDER BY Name");
        }

        public int SaveWarehouse(Warehouse w)
        {
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Warehouses (Code, Name, Address, ManagerId, IsActive)
                    VALUES (@c, @n, @a, @m, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Warehouses SET Code=@c, Name=@n, Address=@a, ManagerId=@m, IsActive=@act WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", w.Id), P("@c", w.Code), P("@n", w.Name), P("@a", w.Address),
                P("@m", w.ManagerId), P("@act", w.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        // ==================== NHẬP KHO ====================

        public List<StockInvoice> SearchStockIn(string keyword = null, string status = null)
        {
            return QueryList<StockInvoice>(
                @"SELECT si.*, w.Name AS WarehouseName, s.Name AS SupplierName
                  FROM dbo.StockInvoices si
                  JOIN dbo.Warehouses w ON w.Id = si.WarehouseId
                  LEFT JOIN dbo.Suppliers s ON s.Id = si.SupplierId
                  WHERE (@kw IS NULL OR si.Code LIKE '%' + @kw + '%' OR s.Name LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR si.Status = @st)
                  ORDER BY si.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@st", status));
        }

        public StockInvoice GetStockIn(int id)
        {
            return QuerySingle<StockInvoice>(
                @"SELECT si.*, w.Name AS WarehouseName, s.Name AS SupplierName
                  FROM dbo.StockInvoices si
                  JOIN dbo.Warehouses w ON w.Id = si.WarehouseId
                  LEFT JOIN dbo.Suppliers s ON s.Id = si.SupplierId WHERE si.Id=@id",
                P("@id", id));
        }

        public List<StockInvoiceItem> GetStockInItems(int invoiceId)
        {
            return QueryList<StockInvoiceItem>(
                @"SELECT si.*, p.Code AS PartCode, p.Name AS PartName
                  FROM dbo.StockInvoiceItems si JOIN dbo.Parts p ON p.Id = si.PartId
                  WHERE si.StockInvoiceId=@id",
                P("@id", invoiceId));
        }

        /// <summary>
        /// Tạo phiếu nhập (mã tự sinh trong SP). Trả về Id phiếu.
        /// </summary>
        public int CreateStockIn(int warehouseId, int? supplierId, string note, string createdBy)
        {
            return DbHelper.ExecuteProcReturnId("sp_CreateStockIn",
                P("@WarehouseId", warehouseId), P("@SupplierId", supplierId),
                P("@Note", note), P("@CreatedBy", createdBy),
                P("@Code", System.Data.SqlDbType.NVarChar, 20, ParameterDirection.Output),
                P("@StockInvoiceId", System.Data.SqlDbType.Int, ParameterDirection.Output));
        }

        public void AddStockInItem(int invoiceId, int partId, decimal quantity, decimal costPrice)
        {
            DbHelper.ExecuteProcNonQuery("sp_AddStockInItem",
                P("@StockInvoiceId", invoiceId), P("@PartId", partId), P("@Quantity", quantity),
                P("@CostPrice", costPrice));
        }

        public void CancelStockIn(int id, string cancelledBy)
        {
            DbHelper.ExecuteProcNonQuery("sp_CancelStockIn", P("@StockInvoiceId", id), P("@CancelledBy", cancelledBy));
        }

        // ==================== XUẤT KHO ====================

        public List<StockOutInvoice> SearchStockOut(string keyword = null, string status = null)
        {
            return QueryList<StockOutInvoice>(
                @"SELECT so.*, w.Name AS WarehouseName
                  FROM dbo.StockOutInvoices so JOIN dbo.Warehouses w ON w.Id = so.WarehouseId
                  WHERE (@kw IS NULL OR so.Code LIKE '%' + @kw + '%' OR so.ReferenceCode LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR so.Status = @st)
                  ORDER BY so.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@st", status));
        }

        public StockOutInvoice GetStockOut(int id)
        {
            return QuerySingle<StockOutInvoice>(
                @"SELECT so.*, w.Name AS WarehouseName
                  FROM dbo.StockOutInvoices so JOIN dbo.Warehouses w ON w.Id = so.WarehouseId WHERE so.Id=@id",
                P("@id", id));
        }

        public List<StockOutInvoiceItem> GetStockOutItems(int invoiceId)
        {
            return QueryList<StockOutInvoiceItem>(
                @"SELECT so.*, p.Code AS PartCode, p.Name AS PartName
                  FROM dbo.StockOutInvoiceItems so JOIN dbo.Parts p ON p.Id = so.PartId
                  WHERE so.StockOutInvoiceId=@id",
                P("@id", invoiceId));
        }

        /// <summary>
        /// Tạo phiếu xuất với danh sách chi tiết (sp_CreateStockOut). Trả về Id phiếu.
        /// </summary>
        public int CreateStockOut(int warehouseId, int? employeeId, string reason,
                                  string referenceCode, string note, string createdBy,
                                  List<StockOutInvoiceItem> items)
        {
            var table = new System.Data.DataTable();
            table.Columns.Add("PartId", typeof(int));
            table.Columns.Add("Quantity", typeof(decimal));
            table.Columns.Add("SalePrice", typeof(decimal));
            foreach (var it in items)
                table.Rows.Add(it.PartId, it.Quantity, it.SalePrice);

            return DbHelper.ExecuteProcReturnId("sp_CreateStockOut",
                P("@WarehouseId", warehouseId), P("@EmployeeId", employeeId),
                P("@Reason", reason), P("@ReferenceCode", referenceCode), P("@Note", note),
                P("@CreatedBy", createdBy), DbHelper.ItemsParam("dbo.dtv_StockOutItems", table),
                P("@Code", System.Data.SqlDbType.NVarChar, 20, ParameterDirection.Output),
                P("@StockOutInvoiceId", System.Data.SqlDbType.Int, ParameterDirection.Output));
        }

        public void CancelStockOut(int id, string cancelledBy)
        {
            DbHelper.ExecuteProcNonQuery("sp_CancelStockOut", P("@StockOutInvoiceId", id), P("@CancelledBy", cancelledBy));
        }

        // ==================== KIỂM KHO ====================

        public List<InventoryCount> SearchInventoryCounts(string status = null)
        {
            return QueryList<InventoryCount>(
                @"SELECT ic.*, w.Name AS WarehouseName FROM dbo.InventoryCounts ic
                  JOIN dbo.Warehouses w ON w.Id = ic.WarehouseId
                  WHERE (@st IS NULL OR ic.Status = @st) ORDER BY ic.Id DESC",
                P("@st", status));
        }

        public InventoryCount GetInventoryCount(int id)
        {
            return QuerySingle<InventoryCount>(
                @"SELECT ic.*, w.Name AS WarehouseName FROM dbo.InventoryCounts ic
                  JOIN dbo.Warehouses w ON w.Id = ic.WarehouseId WHERE ic.Id=@id",
                P("@id", id));
        }

        public List<InventoryCountItem> GetInventoryCountItems(int countId)
        {
            return QueryList<InventoryCountItem>(
                @"SELECT ci.*, p.Code AS PartCode, p.Name AS PartName FROM dbo.InventoryCountItems ci
                  JOIN dbo.Parts p ON p.Id = ci.PartId WHERE ci.InventoryCountId=@id",
                P("@id", countId));
        }

        /// <summary>
        /// Tạo phiếu kiểm kê (mã tự sinh trong SP), trả về Id.
        /// </summary>
        public int CreateInventoryCount(int warehouseId, string note, string createdBy)
        {
            return DbHelper.ExecuteProcReturnId("sp_CreateInventoryCount",
                P("@WarehouseId", warehouseId), P("@Note", note), P("@CreatedBy", createdBy),
                P("@Code", System.Data.SqlDbType.NVarChar, 20, ParameterDirection.Output),
                P("@CountId", System.Data.SqlDbType.Int, ParameterDirection.Output));
        }

        public void UpdateCountItem(int countItemId, decimal actualQuantity)
        {
            DbHelper.ExecuteProcNonQuery("sp_UpdateCountItem",
                P("@CountItemId", countItemId), P("@ActualQuantity", actualQuantity));
        }

        public void CompleteInventoryCount(int countId, string completedBy)
        {
            DbHelper.ExecuteProcNonQuery("sp_CompleteInventoryCount",
                P("@CountId", countId), P("@CompletedBy", completedBy));
        }

        // ==================== ĐIỀU CHỈNH TỒN ====================

        public void AdjustInventory(int partId, int warehouseId, decimal newQuantity, string reason, string createdBy)
        {
            DbHelper.ExecuteProcNonQuery("sp_AdjustInventory",
                P("@PartId", partId), P("@WarehouseId", warehouseId), P("@NewQuantity", newQuantity),
                P("@Reason", reason), P("@CreatedBy", createdBy));
        }

        public List<InventoryAdjustment> GetAdjustments(string keyword = null)
        {
            return QueryList<InventoryAdjustment>(
                @"SELECT ia.*, w.Name AS WarehouseName, p.Code AS PartCode, p.Name AS PartName
                  FROM dbo.InventoryAdjustments ia
                  JOIN dbo.Warehouses w ON w.Id = ia.WarehouseId
                  JOIN dbo.Parts p ON p.Id = ia.PartId
                  WHERE (@kw IS NULL OR ia.Code LIKE '%' + @kw + '%' OR p.Name LIKE '%' + @kw + '%')
                  ORDER BY ia.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        // ==================== NHẬT KÝ KHO ====================

        public List<StockLog> GetStockLogs(int? partId = null, System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<StockLog>(
                @"SELECT sl.*, p.Code AS PartCode, p.Name AS PartName, w.Name AS WarehouseName
                  FROM dbo.StockLogs sl
                  JOIN dbo.Parts p ON p.Id = sl.PartId
                  JOIN dbo.Warehouses w ON w.Id = sl.WarehouseId
                  WHERE (@p IS NULL OR sl.PartId = @p)
                    AND (@from IS NULL OR sl.CreatedAt >= @from)
                    AND (@to IS NULL OR sl.CreatedAt < DATEADD(DAY, 1, @to))
                  ORDER BY sl.Id DESC",
                P("@p", partId), P("@from", from), P("@to", to));
        }
    }
}
