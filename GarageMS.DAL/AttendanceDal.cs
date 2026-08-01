using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// AttendanceDal - Chấm công, kỳ lương, bảng lương, thưởng/phạt.
    /// </summary>
    public class AttendanceDal : BaseRepository
    {
        // ==================== CHẤM CÔNG ====================

        public List<Attendance> GetAttendances(System.DateTime? from = null, System.DateTime? to = null, int? employeeId = null)
        {
            return QueryList<Attendance>(
                @"SELECT a.*, e.Code AS EmployeeCode, e.FullName AS EmployeeName, s.Name AS ShiftName
                  FROM dbo.Attendances a
                  JOIN dbo.Employees e ON e.Id = a.EmployeeId
                  LEFT JOIN dbo.Shifts s ON s.Id = a.ShiftId
                  WHERE (@from IS NULL OR a.AttendanceDate >= @from)
                    AND (@to IS NULL OR a.AttendanceDate <= @to)
                    AND (@emp IS NULL OR a.EmployeeId = @emp)
                  ORDER BY a.AttendanceDate DESC, a.EmployeeId",
                P("@from", from), P("@to", to), P("@emp", employeeId));
        }

        public Attendance GetAttendance(int employeeId, System.DateTime date)
        {
            return QuerySingle<Attendance>(
                @"SELECT a.*, e.Code AS EmployeeCode, e.FullName AS EmployeeName, s.Name AS ShiftName
                  FROM dbo.Attendances a
                  JOIN dbo.Employees e ON e.Id = a.EmployeeId
                  LEFT JOIN dbo.Shifts s ON s.Id = a.ShiftId
                  WHERE a.EmployeeId=@emp AND a.AttendanceDate=@d",
                P("@emp", employeeId), P("@d", date));
        }

        public int SaveAttendance(Attendance a)
        {
            var dt = Query(
                @"IF NOT EXISTS (SELECT 1 FROM dbo.Attendances WHERE EmployeeId=@emp AND AttendanceDate=@d)
                  BEGIN
                    INSERT INTO dbo.Attendances (EmployeeId, ShiftId, AttendanceDate, CheckIn, CheckOut,
                        IsLate, IsEarlyLeave, IsAbsent, WorkHours, Note)
                    VALUES (@emp, @shift, @d, @in, @out, @late, @early, @absent, @hours, @note);
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Attendances SET ShiftId=@shift, CheckIn=@in, CheckOut=@out,
                        IsLate=@late, IsEarlyLeave=@early, IsAbsent=@absent, WorkHours=@hours, Note=@note
                    WHERE EmployeeId=@emp AND AttendanceDate=@d;
                  END
                  SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;",
                P("@emp", a.EmployeeId), P("@shift", a.ShiftId), P("@d", a.AttendanceDate),
                P("@in", a.CheckIn), P("@out", a.CheckOut), P("@late", a.IsLate),
                P("@early", a.IsEarlyLeave), P("@absent", a.IsAbsent), P("@hours", a.WorkHours),
                P("@note", a.Note));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void DeleteAttendance(int employeeId, System.DateTime date)
        {
            Execute("DELETE FROM dbo.Attendances WHERE EmployeeId=@emp AND AttendanceDate=@d",
                P("@emp", employeeId), P("@d", date));
        }

        // ==================== KỲ LƯƠNG ====================

        public List<SalaryPeriod> GetSalaryPeriods()
        {
            return QueryList<SalaryPeriod>("SELECT * FROM dbo.SalaryPeriods ORDER BY Id DESC");
        }

        public SalaryPeriod GetSalaryPeriod(int id)
        {
            return QuerySingle<SalaryPeriod>("SELECT * FROM dbo.SalaryPeriods WHERE Id=@id", P("@id", id));
        }

        public int SaveSalaryPeriod(SalaryPeriod p)
        {
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.SalaryPeriods (Code, PeriodName, StartDate, EndDate, Status)
                    VALUES (@c, @n, @s, @e, N'OPEN');
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.SalaryPeriods SET PeriodName=@n, StartDate=@s, EndDate=@e, Status=@st WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", p.Id), P("@c", p.Code), P("@n", p.PeriodName), P("@s", p.StartDate),
                P("@e", p.EndDate), P("@st", p.Status));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        // ==================== BẢNG LƯƠNG ====================

        /// <summary>
        /// Tính lương hàng loạt cho một kỳ (sp_CalculateSalary).
        /// </summary>
        public void CalculateSalary(int periodId)
        {
            DbHelper.ExecuteProcNonQuery("sp_CalculateSalary", P("@PeriodId", periodId));
        }

        public List<Salary> GetSalaries(int? periodId = null)
        {
            return QueryList<Salary>(
                @"SELECT s.*, sp.PeriodName, sp.StartDate, sp.EndDate,
                         e.Code AS EmployeeCode, e.FullName AS EmployeeName, d.Name AS DepartmentName
                  FROM dbo.Salaries s
                  JOIN dbo.SalaryPeriods sp ON sp.Id = s.PeriodId
                  JOIN dbo.Employees e ON e.Id = s.EmployeeId
                  LEFT JOIN dbo.Departments d ON d.Id = e.DepartmentId
                  WHERE (@pid IS NULL OR s.PeriodId = @pid)
                  ORDER BY s.PeriodId DESC, e.FullName",
                P("@pid", periodId));
        }

        public Salary GetSalary(int periodId, int employeeId)
        {
            return QuerySingle<Salary>(
                @"SELECT s.*, sp.PeriodName, e.Code AS EmployeeCode, e.FullName AS EmployeeName
                  FROM dbo.Salaries s
                  JOIN dbo.SalaryPeriods sp ON sp.Id = s.PeriodId
                  JOIN dbo.Employees e ON e.Id = s.EmployeeId
                  WHERE s.PeriodId=@pid AND s.EmployeeId=@emp",
                P("@pid", periodId), P("@emp", employeeId));
        }

        public void UpdateSalaryNote(int salaryId, string note)
        {
            Execute("UPDATE dbo.Salaries SET Note=@note WHERE Id=@id", P("@id", salaryId), P("@note", note));
        }

        public void PaySalary(int salaryId, string paidBy)
        {
            Execute(
                @"UPDATE dbo.Salaries SET Status=N'PAID', PaidDate=GETDATE(), Note=ISNULL(Note, N'') + N' Thanh toán bởi ' + @by
                  WHERE Id=@id",
                P("@id", salaryId), P("@by", paidBy));
        }

        // ==================== THƯỞNG / PHẠT ====================

        public List<Bonus> GetBonuses(int? periodId = null, int? employeeId = null)
        {
            return QueryList<Bonus>(
                @"SELECT b.*, e.FullName AS EmployeeName
                  FROM dbo.Bonuses b JOIN dbo.Employees e ON e.Id = b.EmployeeId
                  WHERE (@pid IS NULL OR b.PeriodId = @pid) AND (@emp IS NULL OR b.EmployeeId = @emp)
                  ORDER BY b.Id DESC",
                P("@pid", periodId), P("@emp", employeeId));
        }

        public List<Fine> GetFines(int? periodId = null, int? employeeId = null)
        {
            return QueryList<Fine>(
                @"SELECT f.*, e.FullName AS EmployeeName
                  FROM dbo.Fines f JOIN dbo.Employees e ON e.Id = f.EmployeeId
                  WHERE (@pid IS NULL OR f.PeriodId = @pid) AND (@emp IS NULL OR f.EmployeeId = @emp)
                  ORDER BY f.Id DESC",
                P("@pid", periodId), P("@emp", employeeId));
        }

        public void SaveBonus(Bonus b)
        {
            Execute(
                @"INSERT INTO dbo.Bonuses (EmployeeId, PeriodId, BonusDate, Amount, Reason, CreatedBy)
                  VALUES (@emp, @pid, @d, @amt, @rs, @by)",
                P("@emp", b.EmployeeId), P("@pid", b.PeriodId), P("@d", b.BonusDate),
                P("@amt", b.Amount), P("@rs", b.Reason), P("@by", b.CreatedBy));
        }

        public void SaveFine(Fine f)
        {
            Execute(
                @"INSERT INTO dbo.Fines (EmployeeId, PeriodId, FineDate, Amount, Reason, CreatedBy)
                  VALUES (@emp, @pid, @d, @amt, @rs, @by)",
                P("@emp", f.EmployeeId), P("@pid", f.PeriodId), P("@d", f.FineDate),
                P("@amt", f.Amount), P("@rs", f.Reason), P("@by", f.CreatedBy));
        }
    }
}
