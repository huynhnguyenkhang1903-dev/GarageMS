using System;

namespace GarageMS.DTO
{
    // ============ PHÒNG BAN / CHỨC DANH ============
    public class Department : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }
    }

    public class Position : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int? DepartmentId { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ NHÂN VIÊN ============
    public class Employee : BaseDto
    {
        public string Code { get; set; }
        public string FullName { get; set; }
        public string Gender { get; set; }
        public DateTime? Birthday { get; set; }
        public int? Age { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string IdNumber { get; set; }
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public int? PositionId { get; set; }
        public string PositionName { get; set; }
        public DateTime? HireDate { get; set; }
        public decimal BaseSalary { get; set; }
        public decimal PayRate { get; set; }
        public string BankAccount { get; set; }
        public string BankName { get; set; }
        public string PhotoPath { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    // ============ CA LÀM ============
    public class Shift : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Note { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ CHẤM CÔNG ============
    public class Attendance : BaseDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public int? ShiftId { get; set; }
        public string ShiftName { get; set; }
        public DateTime? AttendanceDate { get; set; }
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public bool IsLate { get; set; }
        public bool IsEarlyLeave { get; set; }
        public bool IsAbsent { get; set; }
        public decimal WorkHours { get; set; }
        public string Note { get; set; }
    }

    // ============ KỲ LƯƠNG / BẢNG LƯƠNG ============
    public class SalaryPeriod : BaseDto
    {
        public string Code { get; set; }
        public string PeriodName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; }
    }

    public class Salary : BaseDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string DepartmentName { get; set; }
        public int PeriodId { get; set; }
        public string PeriodName { get; set; }
        public decimal BaseSalary { get; set; }
        public int WorkDays { get; set; }
        public int PaidLeaveDays { get; set; }
        public int UnpaidLeaveDays { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal Allowance { get; set; }
        public decimal BonusAmount { get; set; }
        public decimal FineAmount { get; set; }
        public decimal SocialInsurance { get; set; }
        public decimal AdvanceAmount { get; set; }
        public decimal NetSalary { get; set; }
        public string Status { get; set; }
        public DateTime? PaidDate { get; set; }
        public string Note { get; set; }
    }

    // ============ THƯỞNG / PHẠT ============
    public class Bonus : BaseDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int? PeriodId { get; set; }
        public DateTime? BonusDate { get; set; }
        public decimal Amount { get; set; }
        public string Reason { get; set; }
        public string CreatedBy { get; set; }
    }

    public class Fine : BaseDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int? PeriodId { get; set; }
        public DateTime? FineDate { get; set; }
        public decimal Amount { get; set; }
        public string Reason { get; set; }
        public string CreatedBy { get; set; }
    }
}
