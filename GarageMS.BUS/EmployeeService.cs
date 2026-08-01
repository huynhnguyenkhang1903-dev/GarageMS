using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// EmployeeService - Nghiệp vụ nhân viên, phòng ban, chức danh, ca làm.
    /// </summary>
    public class EmployeeService
    {
        private readonly EmployeeDal _dal = new EmployeeDal();

        public List<Employee> Search(string keyword = null, int? departmentId = null) => _dal.Search(keyword, departmentId);

        public List<Employee> GetAllIncludingInactive(string keyword = null) => _dal.GetAllIncludingInactive(keyword);

        public Employee GetById(int id) => _dal.GetById(id);

        public List<Department> GetDepartments() => _dal.GetAllDepartments();

        public List<Position> GetPositions(int? departmentId = null) => _dal.GetAllPositions(departmentId);

        public List<Shift> GetShifts() => _dal.GetAllShifts();

        public OperationResult Save(Employee e)
        {
            if (!Validator.IsRequired(e.Code) || !Validator.IsRequired(e.FullName))
                return OperationResult.Fail("Mã và họ tên nhân viên là bắt buộc.");
            if (!string.IsNullOrEmpty(e.Email) && !Validator.IsEmail(e.Email))
                return OperationResult.Fail("Email không hợp lệ.");
            if (e.BaseSalary < 0) return OperationResult.Fail("Lương cơ bản không được âm.");

            try
            {
                var id = _dal.Save(e);
                DbHelper.Log("SAVE", "Employee", "Employees", id.ToString(), null, e.FullName);
                return OperationResult.Ok("Đã lưu nhân viên " + e.FullName + ".", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Delete(int id)
        {
            try
            {
                _dal.Delete(id);
                return OperationResult.Ok("Đã xóa nhân viên.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult SaveDepartment(Department d)
        {
            if (string.IsNullOrWhiteSpace(d.Code) || string.IsNullOrWhiteSpace(d.Name))
                return OperationResult.Fail("Mã và tên phòng ban là bắt buộc.");
            try
            {
                var id = _dal.SaveDepartment(d);
                return OperationResult.Ok("Đã lưu phòng ban.", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult SavePosition(Position p)
        {
            if (string.IsNullOrWhiteSpace(p.Code) || string.IsNullOrWhiteSpace(p.Name))
                return OperationResult.Fail("Mã và tên chức danh là bắt buộc.");
            try
            {
                var id = _dal.SavePosition(p);
                return OperationResult.Ok("Đã lưu chức danh.", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult SaveShift(Shift s)
        {
            if (string.IsNullOrWhiteSpace(s.Code) || string.IsNullOrWhiteSpace(s.Name))
                return OperationResult.Fail("Mã và tên ca làm là bắt buộc.");
            try
            {
                var id = _dal.SaveShift(s);
                return OperationResult.Ok("Đã lưu ca làm.", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
