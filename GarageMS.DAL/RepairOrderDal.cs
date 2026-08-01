using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// RepairOrderDal - Phiếu sửa chữa, dịch vụ/phụ tùng trong phiếu, giao việc, lịch sử trạng thái.
    /// </summary>
    public class RepairOrderDal : BaseRepository
    {
        // ==================== PHIẾU SỬA CHỮA ====================

        public List<RepairOrder> Search(string keyword = null, string status = null,
                                        int? customerId = null, int? vehicleId = null,
                                        System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<RepairOrder>(
                @"SELECT * FROM dbo.vw_RepairOrders
                  WHERE (@kw IS NULL OR Code LIKE '%' + @kw + '%' OR CustomerName LIKE '%' + @kw + '%'
                         OR PlateNumber LIKE '%' + @kw + '%' OR CustomerPhone LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR Status = @st)
                    AND (@cus IS NULL OR CustomerId = @cus)
                    AND (@ve IS NULL OR VehicleId = @ve)
                    AND (@from IS NULL OR ReceivedDate >= @from)
                    AND (@to IS NULL OR ReceivedDate < DATEADD(DAY, 1, @to))
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@st", status),
                P("@cus", customerId), P("@ve", vehicleId), P("@from", from), P("@to", to));
        }

        public RepairOrder GetById(int id)
        {
            return QuerySingle<RepairOrder>("SELECT * FROM dbo.vw_RepairOrders WHERE Id=@id", P("@id", id));
        }

        public List<RepairOrder> GetByStatus(params string[] statuses)
        {
            var sql = "SELECT * FROM dbo.vw_RepairOrders WHERE Status IN (" +
                      string.Join(",", statuses.Select(s => "N'" + s + "'")) + ") ORDER BY Id DESC";
            return QueryList<RepairOrder>(sql);
        }

        /// <summary>
        /// Tạo phiếu sửa chữa (mã tự sinh trong SP). Trả về Id phiếu.
        /// </summary>
        public int Create(RepairOrder ro, int? userId = null)
        {
            return DbHelper.ExecuteProcReturnId("sp_CreateRepairOrder",
                P("@CustomerId", ro.CustomerId), P("@VehicleId", ro.VehicleId),
                P("@AdvisorId", ro.AdvisorId), P("@ReceivedOdometer", ro.ReceivedOdometer),
                P("@FuelLevel", ro.FuelLevel), P("@Complaint", ro.Complaint),
                P("@IsUrgent", ro.IsUrgent), P("@Note", ro.Note),
                P("@CreatedBy", ro.CreatedBy),
                P("@Code", System.Data.SqlDbType.NVarChar, 20, System.Data.ParameterDirection.Output),
                P("@RepairOrderId", System.Data.SqlDbType.Int, System.Data.ParameterDirection.Output));
        }

        public void UpdateHeader(RepairOrder ro)
        {
            Execute(
                @"UPDATE dbo.RepairOrders SET Complaint=@comp, ReceivedOdometer=@odo, FuelLevel=@fuel,
                   Note=@note, IsUrgent=@urgent, UpdatedAt=GETDATE()
                  WHERE Id=@id",
                P("@id", ro.Id), P("@comp", ro.Complaint), P("@odo", ro.ReceivedOdometer),
                P("@fuel", ro.FuelLevel), P("@note", ro.Note), P("@urgent", ro.IsUrgent));
        }

        public void UpdateStatus(int repairOrderId, string newStatus, string note = null, int? userId = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_UpdateRepairOrderStatus",
                P("@RepairOrderId", repairOrderId), P("@NewStatus", newStatus),
                P("@UserId", userId ?? SessionContext.CurrentUserId), P("@Note", note));
        }

        /// <summary>
        /// Hoàn thành phiếu sửa chữa (xuất kho + tạo hóa đơn). Trả về Id hóa đơn.
        /// </summary>
        public int Complete(int repairOrderId, int? userId = null)
        {
            return DbHelper.ExecuteProcReturnId("sp_CompleteRepairOrder",
                P("@RepairOrderId", repairOrderId),
                P("@UserId", userId ?? SessionContext.CurrentUserId),
                P("@InvoiceId", System.Data.SqlDbType.Int, System.Data.ParameterDirection.Output));
        }

        public void UpdateDiagnosis(int id, string diagnosis, decimal estimatedCost, int? diagnosisBy)
        {
            Execute(
                @"UPDATE dbo.RepairOrders SET Diagnosis=@d, EstimatedCost=@c, DiagnosisByEmployeeId=@by,
                   DiagnosisDate=GETDATE(), UpdatedAt=GETDATE() WHERE Id=@id",
                P("@id", id), P("@d", diagnosis), P("@c", estimatedCost), P("@by", diagnosisBy));
        }

        // ==================== DỊCH VỤ TRONG PHIẾU ====================

        public List<RepairOrderService> GetServices(int repairOrderId)
        {
            return QueryList<RepairOrderService>(
                @"SELECT rs.*, s.Code AS ServiceCode, s.Name AS ServiceName, e.FullName AS TechnicianName
                  FROM dbo.RepairOrderServices rs
                  JOIN dbo.Services s ON s.Id = rs.ServiceId
                  LEFT JOIN dbo.Employees e ON e.Id = rs.AssignedToEmployeeId
                  WHERE rs.RepairOrderId=@id ORDER BY rs.Id",
                P("@id", repairOrderId));
        }

        public void AddService(int repairOrderId, int serviceId, int quantity, decimal price, decimal discount = 0)
        {
            DbHelper.ExecuteProcNonQuery("sp_AddRepairService",
                P("@RepairOrderId", repairOrderId), P("@ServiceId", serviceId),
                P("@Quantity", quantity), P("@Price", price), P("@Discount", discount));
        }

        public void RemoveService(int serviceId)
        {
            Execute("UPDATE dbo.RepairOrderServices SET Status=N'CANCELLED' WHERE Id=@id", P("@id", serviceId));
        }

        // ==================== PHỤ TÙNG TRONG PHIẾU ====================

        public List<RepairOrderPart> GetParts(int repairOrderId)
        {
            return QueryList<RepairOrderPart>(
                @"SELECT rp.*, p.Code AS PartCode, p.Name AS PartName, w.Name AS WarehouseName,
                         dbo.fn_GetStockOnHand(rp.PartId, DEFAULT) AS StockAvailable
                  FROM dbo.RepairOrderParts rp
                  JOIN dbo.Parts p ON p.Id = rp.PartId
                  LEFT JOIN dbo.Warehouses w ON w.Id = rp.WarehouseId
                  WHERE rp.RepairOrderId=@id ORDER BY rp.Id",
                P("@id", repairOrderId));
        }

        public void AddPart(int repairOrderId, int partId, decimal quantity, decimal costPrice,
                            decimal salePrice, decimal discount = 0, int? warehouseId = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_AddRepairPart",
                P("@RepairOrderId", repairOrderId), P("@PartId", partId),
                P("@Quantity", quantity), P("@CostPrice", costPrice), P("@SalePrice", salePrice),
                P("@Discount", discount), P("@WarehouseId", warehouseId));
        }

        public void RemovePart(int partId)
        {
            Execute("UPDATE dbo.RepairOrderParts SET Status=N'RETURNED' WHERE Id=@id", P("@id", partId));
        }

        // ==================== LỊCH SỬ TRẠNG THÁI ====================

        public List<RepairOrderStatusHistory> GetStatusHistory(int repairOrderId)
        {
            return QueryList<RepairOrderStatusHistory>(
                "SELECT * FROM dbo.vw_RepairOrderHistory WHERE RepairOrderId=@id ORDER BY Id",
                P("@id", repairOrderId));
        }

        // ==================== GIAO VIỆC / TIẾN ĐỘ ====================

        public List<Assignment> GetAssignments(int? repairOrderId = null, int? technicianId = null)
        {
            return QueryList<Assignment>(
                @"SELECT a.*, ro.Code AS RepairOrderCode, e.FullName AS TechnicianName,
                         s.Name AS ServiceName
                  FROM dbo.Assignments a
                  JOIN dbo.RepairOrders ro ON ro.Id = a.RepairOrderId
                  JOIN dbo.Employees e ON e.Id = a.TechnicianId
                  LEFT JOIN dbo.Services s ON s.Id = a.ServiceId
                  WHERE (@ro IS NULL OR a.RepairOrderId = @ro)
                    AND (@tech IS NULL OR a.TechnicianId = @tech)
                  ORDER BY a.Id DESC",
                P("@ro", repairOrderId), P("@tech", technicianId));
        }

        public int CreateAssignment(Assignment a)
        {
            var dt = Query(
                @"INSERT INTO dbo.Assignments (RepairOrderId, ServiceId, TechnicianId, TaskName, Description,
                    Status, ProgressPercent, StartDate, DueDate, Note, CreatedBy)
                  VALUES (@ro, @sv, @tech, @task, @desc, N'ASSIGNED', 0, GETDATE(), @due, @note, @by);
                  SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;",
                P("@ro", a.RepairOrderId), P("@sv", a.ServiceId), P("@tech", a.TechnicianId),
                P("@task", a.TaskName), P("@desc", a.Description), P("@due", a.DueDate),
                P("@note", a.Note), P("@by", a.Note));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0][0] : 0;
        }

        public void UpdateAssignmentProgress(int id, int progressPercent, string status = null)
        {
            Execute(
                @"UPDATE dbo.Assignments SET ProgressPercent=@p,
                   Status = ISNULL(@st, Status),
                   CompletedDate = CASE WHEN @p >= 100 THEN GETDATE() ELSE CompletedDate END
                  WHERE Id=@id",
                P("@id", id), P("@p", progressPercent), P("@st", status));
        }

        // ==================== DANH SÁCH KỸ THUẬT VIÊN ====================

        public List<Employee> GetTechnicians()
        {
            return QueryList<Employee>(
                @"SELECT e.*, d.Name AS DepartmentName, p.Name AS PositionName
                  FROM dbo.Employees e
                  LEFT JOIN dbo.Departments d ON d.Id = e.DepartmentId
                  LEFT JOIN dbo.Positions p ON p.Id = e.PositionId
                  WHERE e.IsActive=1 AND e.Status <> N'TERMINATED'
                    AND (p.Name LIKE N'%kỹ thuật%' OR e.Id IN (SELECT DISTINCT TechnicianId FROM dbo.Assignments))
                  ORDER BY e.FullName");
        }
    }
}
