using System;
using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// AttendanceService - Nghiệp vụ chấm công, kỳ lương, bảng lương, thưởng/phạt.
    /// </summary>
    public class AttendanceService
    {
        private readonly AttendanceDal _dal = new AttendanceDal();

        public List<Attendance> GetAttendances(DateTime? from = null, DateTime? to = null, int? employeeId = null)
            => _dal.GetAttendances(from, to, employeeId);

        public Attendance GetAttendance(int employeeId, DateTime date) => _dal.GetAttendance(employeeId, date);

        public OperationResult SaveAttendance(Attendance a)
        {
            if (a.EmployeeId <= 0) return OperationResult.Fail("Vui lòng chọn nhân viên.");
            if (!a.AttendanceDate.HasValue) return OperationResult.Fail("Vui lòng chọn ngày chấm công.");
            if (a.CheckIn.HasValue && a.CheckOut.HasValue && a.CheckIn > a.CheckOut)
                return OperationResult.Fail("Giờ vào phải nhỏ hơn giờ ra.");
            try
            {
                _dal.SaveAttendance(a);
                return OperationResult.Ok("Đã lưu chấm công.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult DeleteAttendance(int employeeId, DateTime date)
        {
            try { _dal.DeleteAttendance(employeeId, date); return OperationResult.Ok("Đã xóa chấm công."); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== LƯƠNG ====================

        public List<SalaryPeriod> GetSalaryPeriods() => _dal.GetSalaryPeriods();

        public SalaryPeriod GetSalaryPeriod(int id) => _dal.GetSalaryPeriod(id);

        public OperationResult SaveSalaryPeriod(SalaryPeriod p)
        {
            if (string.IsNullOrWhiteSpace(p.PeriodName)) return OperationResult.Fail("Vui lòng nhập tên kỳ lương.");
            if (!p.StartDate.HasValue || !p.EndDate.HasValue) return OperationResult.Fail("Vui lòng chọn ngày bắt đầu và kết thúc.");
            if (p.StartDate > p.EndDate) return OperationResult.Fail("Ngày bắt đầu phải trước ngày kết thúc.");
            try
            {
                var id = _dal.SaveSalaryPeriod(p);
                return OperationResult.Ok("Đã lưu kỳ lương.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult CalculateSalary(int periodId)
        {
            try
            {
                _dal.CalculateSalary(periodId);
                return OperationResult.Ok("Đã tính lương cho kỳ.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public List<Salary> GetSalaries(int? periodId = null) => _dal.GetSalaries(periodId);

        public OperationResult PaySalary(int salaryId)
        {
            try
            {
                _dal.PaySalary(salaryId, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã xác nhận thanh toán lương.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== THƯỞNG / PHẠT ====================

        public List<Bonus> GetBonuses(int? periodId = null, int? employeeId = null) => _dal.GetBonuses(periodId, employeeId);

        public List<Fine> GetFines(int? periodId = null, int? employeeId = null) => _dal.GetFines(periodId, employeeId);

        public OperationResult SaveBonus(Bonus b)
        {
            if (b.EmployeeId <= 0) return OperationResult.Fail("Vui lòng chọn nhân viên.");
            if (b.Amount <= 0) return OperationResult.Fail("Số tiền phải lớn hơn 0.");
            b.CreatedBy = SessionContext.CurrentUsername;
            if (!b.BonusDate.HasValue) b.BonusDate = DateTime.Today;
            try { _dal.SaveBonus(b); return OperationResult.Ok("Đã lưu khoản thưởng."); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult SaveFine(Fine f)
        {
            if (f.EmployeeId <= 0) return OperationResult.Fail("Vui lòng chọn nhân viên.");
            if (f.Amount <= 0) return OperationResult.Fail("Số tiền phải lớn hơn 0.");
            f.CreatedBy = SessionContext.CurrentUsername;
            if (!f.FineDate.HasValue) f.FineDate = DateTime.Today;
            try { _dal.SaveFine(f); return OperationResult.Ok("Đã lưu khoản phạt."); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
