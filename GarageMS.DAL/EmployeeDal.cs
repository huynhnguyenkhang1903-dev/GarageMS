using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// EmployeeDal - Nhân viên, phòng ban, chức danh, ca làm.
    /// </summary>
    public class EmployeeDal : BaseRepository
    {
        // ==================== NHÂN VIÊN ====================

        public List<Employee> Search(string keyword = null, int? departmentId = null)
        {
            return QueryList<Employee>(
                @"SELECT * FROM dbo.vw_Employees
                  WHERE IsActive=1
                    AND (@kw IS NULL OR FullName LIKE '%' + @kw + '%' OR Code LIKE '%' + @kw + '%'
                         OR Phone LIKE '%' + @kw + '%' OR Email LIKE '%' + @kw + '%')
                    AND (@dept IS NULL OR DepartmentId = @dept)
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@dept", departmentId));
        }

        public List<Employee> GetAllIncludingInactive(string keyword = null)
        {
            return QueryList<Employee>(
                @"SELECT * FROM dbo.vw_Employees
                  WHERE (@kw IS NULL OR FullName LIKE '%' + @kw + '%' OR Code LIKE '%' + @kw + '%')
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public Employee GetById(int id)
        {
            return QuerySingle<Employee>("SELECT * FROM dbo.vw_Employees WHERE Id=@id", P("@id", id));
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            return ToBool(Scalar("SELECT 1 FROM dbo.Employees WHERE Code=@c AND Id<>@id",
                P("@c", code), P("@id", excludeId)));
        }

        public int Save(Employee e)
        {
            if (CodeExists(e.Code, e.Id))
                throw new System.Exception("Mã nhân viên đã tồn tại.");

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Employees (Code, FullName, Gender, Birthday, Phone, Email, Address, IdNumber,
                        DepartmentId, PositionId, HireDate, BaseSalary, PayRate, BankAccount, BankName, Status, Note, IsActive)
                    VALUES (@c, @f, @g, @b, @p, @e, @a, @idn, @dept, @pos, @hire, @base, @rate, @bank, @bankn, N'ACTIVE', @note, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Employees SET Code=@c, FullName=@f, Gender=@g, Birthday=@b, Phone=@p, Email=@e,
                        Address=@a, IdNumber=@idn, DepartmentId=@dept, PositionId=@pos, HireDate=@hire,
                        BaseSalary=@base, PayRate=@rate, BankAccount=@bank, BankName=@bankn,
                        Status=@st, Note=@note, IsActive=@act, UpdatedAt=GETDATE()
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", e.Id), P("@c", e.Code), P("@f", e.FullName), P("@g", e.Gender),
                P("@b", e.Birthday), P("@p", e.Phone), P("@e", e.Email), P("@a", e.Address),
                P("@idn", e.IdNumber), P("@dept", e.DepartmentId), P("@pos", e.PositionId),
                P("@hire", e.HireDate), P("@base", e.BaseSalary), P("@rate", e.PayRate),
                P("@bank", e.BankAccount), P("@bankn", e.BankName), P("@st", e.Status),
                P("@note", e.Note), P("@act", e.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Employees SET IsActive=0, Status=N'TERMINATED' WHERE Id=@id", P("@id", id));
        }

        // ==================== PHÒNG BAN / CHỨC DANH ====================

        public List<Department> GetAllDepartments()
        {
            return QueryList<Department>("SELECT * FROM dbo.Departments WHERE IsActive=1 ORDER BY Name");
        }

        public List<Position> GetAllPositions(int? departmentId = null)
        {
            return QueryList<Position>(
                "SELECT * FROM dbo.Positions WHERE IsActive=1 " +
                (departmentId.HasValue ? "AND DepartmentId=@dept " : "") + "ORDER BY Name",
                P("@dept", departmentId));
        }

        public int SaveDepartment(Department d)
        {
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Departments (Code, Name, IsActive) VALUES (@c, @n, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Departments SET Code=@c, Name=@n, IsActive=@act WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", d.Id), P("@c", d.Code), P("@n", d.Name), P("@act", d.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public int SavePosition(Position p)
        {
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Positions (Code, Name, DepartmentId, IsActive) VALUES (@c, @n, @dept, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Positions SET Code=@c, Name=@n, DepartmentId=@dept, IsActive=@act WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", p.Id), P("@c", p.Code), P("@n", p.Name), P("@dept", p.DepartmentId), P("@act", p.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        // ==================== CA LÀM ====================

        public List<Shift> GetAllShifts()
        {
            return QueryList<Shift>("SELECT * FROM dbo.Shifts WHERE IsActive=1 ORDER BY StartTime");
        }

        public int SaveShift(Shift s)
        {
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Shifts (Code, Name, StartTime, EndTime, Note, IsActive)
                    VALUES (@c, @n, @st, @et, @note, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Shifts SET Code=@c, Name=@n, StartTime=@st, EndTime=@et, Note=@note, IsActive=@act WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", s.Id), P("@c", s.Code), P("@n", s.Name), P("@st", s.StartTime),
                P("@et", s.EndTime), P("@note", s.Note), P("@act", s.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }
    }
}
