using System;
using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// RepairOrderService - Nghiệp vụ phiếu sửa chữa: tiếp nhận, chẩn đoán, báo giá,
    /// duyệt, giao việc, hoàn thành, trả xe.
    /// </summary>
    public class RepairOrderService
    {
        private readonly RepairOrderDal _dal = new RepairOrderDal();
        private readonly WarehouseService _warehouse = new WarehouseService();

        public List<RepairOrder> Search(string keyword = null, string status = null,
                                        int? customerId = null, int? vehicleId = null,
                                        DateTime? from = null, DateTime? to = null)
            => _dal.Search(keyword, status, customerId, vehicleId, from, to);

        public RepairOrder GetById(int id) => _dal.GetById(id);

        public List<RepairOrder> GetByStatus(params string[] statuses) => _dal.GetByStatus(statuses);

        // ==================== TẠO / CẬP NHẬT ====================

        public OperationResult Create(RepairOrder ro)
        {
            if (ro.CustomerId <= 0) return OperationResult.Fail("Vui lòng chọn khách hàng.");
            if (ro.VehicleId <= 0) return OperationResult.Fail("Vui lòng chọn xe.");
            if (string.IsNullOrWhiteSpace(ro.Complaint)) return OperationResult.Fail("Vui lòng nhập mô tả tình trạng xe.");
            ro.CreatedBy = SessionContext.CurrentUsername;

            try
            {
                var id = _dal.Create(ro, SessionContext.CurrentUserId);
                DbHelper.Log("REPAIR_CREATE", "RepairOrder", "RepairOrders", id.ToString());
                return OperationResult.Ok("Đã tạo phiếu tiếp nhận.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult UpdateHeader(RepairOrder ro)
        {
            try
            {
                _dal.UpdateHeader(ro);
                return OperationResult.Ok("Đã cập nhật phiếu.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== DỊCH VỤ / PHỤ TÙNG ====================

        public List<GarageMS.DTO.RepairOrderService> GetServices(int roId) => _dal.GetServices(roId);

        public OperationResult AddService(int roId, int serviceId, int quantity, decimal price, decimal discount)
        {
            if (serviceId <= 0) return OperationResult.Fail("Vui lòng chọn dịch vụ.");
            if (quantity <= 0) return OperationResult.Fail("Số lượng phải lớn hơn 0.");
            try
            {
                _dal.AddService(roId, serviceId, quantity, price, discount);
                return OperationResult.Ok("Đã thêm dịch vụ.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult RemoveService(int id)
        {
            try { _dal.RemoveService(id); return OperationResult.Ok("Đã xóa dịch vụ."); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public List<RepairOrderPart> GetParts(int roId) => _dal.GetParts(roId);

        public OperationResult AddPart(int roId, int partId, decimal quantity, decimal costPrice,
                                       decimal salePrice, decimal discount, int? warehouseId)
        {
            if (partId <= 0) return OperationResult.Fail("Vui lòng chọn phụ tùng.");
            if (quantity <= 0) return OperationResult.Fail("Số lượng phải lớn hơn 0.");
            try
            {
                _dal.AddPart(roId, partId, quantity, costPrice, salePrice, discount, warehouseId);
                return OperationResult.Ok("Đã thêm phụ tùng.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult RemovePart(int id)
        {
            try { _dal.RemovePart(id); return OperationResult.Ok("Đã xóa phụ tùng."); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== TRẠNG THÁI ====================

        public OperationResult UpdateStatus(int roId, string newStatus, string note = null)
        {
            var ro = GetById(roId);
            if (ro == null) return OperationResult.Fail("Không tìm thấy phiếu sửa chữa.");

            try
            {
                _dal.UpdateStatus(roId, newStatus, note, SessionContext.CurrentUserId);
                DbHelper.Log("REPAIR_STATUS", "RepairOrder", "RepairOrders", roId.ToString(),
                    ro.Status, newStatus);
                return OperationResult.Ok("Cập nhật trạng thái thành công.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Diagnose(int roId, string diagnosis, decimal estimatedCost, int? diagnosisBy = null)
        {
            if (string.IsNullOrWhiteSpace(diagnosis)) return OperationResult.Fail("Vui lòng nhập kết quả chẩn đoán.");
            try
            {
                _dal.UpdateDiagnosis(roId, diagnosis, estimatedCost, diagnosisBy ?? SessionContext.CurrentEmployeeId);
                return OperationResult.Ok("Đã lưu chẩn đoán.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Complete(int roId)
        {
            try
            {
                var invoiceId = _dal.Complete(roId, SessionContext.CurrentUserId);
                DbHelper.Log("REPAIR_COMPLETE", "RepairOrder", "RepairOrders", roId.ToString());
                return OperationResult.Ok("Phiếu đã hoàn thành, hóa đơn đã được tạo.", invoiceId);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== GIAO VIỆC ====================

        public List<Assignment> GetAssignments(int? roId = null, int? technicianId = null)
            => _dal.GetAssignments(roId, technicianId);

        public List<Employee> GetTechnicians() => _dal.GetTechnicians();

        public OperationResult CreateAssignment(Assignment a)
        {
            if (a.RepairOrderId <= 0 || a.TechnicianId <= 0) return OperationResult.Fail("Vui lòng chọn phiếu và kỹ thuật viên.");
            try
            {
                var id = _dal.CreateAssignment(a);
                return OperationResult.Ok("Đã giao việc.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult UpdateAssignmentProgress(int id, int percent, string status = null)
        {
            if (percent < 0 || percent > 100) return OperationResult.Fail("Tiến độ phải trong khoảng 0-100.");
            try
            {
                _dal.UpdateAssignmentProgress(id, percent, status);
                return OperationResult.Ok("Đã cập nhật tiến độ.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== LỊCH SỬ ====================

        public List<RepairOrderStatusHistory> GetStatusHistory(int roId) => _dal.GetStatusHistory(roId);
    }
}
