namespace GarageMS.Common
{
    /// <summary>
    /// Constants - Mã hằng số dùng chung toàn ứng dụng.
    /// </summary>
    public static class Constants
    {
        public const string AppName = "GARA MS";
        public const string AppVersion = "1.0.0";

        public const string ConnStringName = "GarageMS";
    }

    /// <summary>
    /// RoleCodes - Mã vai trò hệ thống.
    /// </summary>
    public static class RoleCodes
    {
        public const string Owner = "OWNER";
        public const string Manager = "MANAGER";
        public const string Advisor = "ADVISOR";
        public const string Technician = "TECH";
        public const string Cashier = "CASHIER";
        public const string Stock = "STOCK";
        public const string Accountant = "ACCOUNTANT";
        public const string CustomerService = "CS";
        public const string Customer = "CUSTOMER";
    }

    /// <summary>
    /// Perm - Mã quyền hệ thống (khớp với bảng Permissions).
    /// </summary>
    public static class Perm
    {
        public const string DashboardView = "DASHBOARD_VIEW";

        public const string CustomerView = "CUSTOMER_VIEW";
        public const string CustomerCreate = "CUSTOMER_CREATE";
        public const string CustomerEdit = "CUSTOMER_EDIT";
        public const string CustomerDelete = "CUSTOMER_DELETE";
        public const string CustomerDebt = "CUSTOMER_DEBT";

        public const string VehicleView = "VEHICLE_VIEW";
        public const string VehicleCreate = "VEHICLE_CREATE";
        public const string VehicleEdit = "VEHICLE_EDIT";
        public const string VehicleDelete = "VEHICLE_DELETE";

        public const string ServiceView = "SERVICE_VIEW";
        public const string ServiceCreate = "SERVICE_CREATE";
        public const string ServiceEdit = "SERVICE_EDIT";
        public const string ServiceDelete = "SERVICE_DELETE";

        public const string PartView = "PART_VIEW";
        public const string PartCreate = "PART_CREATE";
        public const string PartEdit = "PART_EDIT";
        public const string PartDelete = "PART_DELETE";
        public const string PartBarcode = "PART_BARCODE";

        public const string SupplierView = "SUPPLIER_VIEW";
        public const string SupplierCreate = "SUPPLIER_CREATE";
        public const string SupplierEdit = "SUPPLIER_EDIT";
        public const string SupplierDelete = "SUPPLIER_DELETE";

        public const string WarehouseView = "WAREHOUSE_VIEW";
        public const string StockInCreate = "STOCKIN_CREATE";
        public const string StockInCancel = "STOCKIN_CANCEL";
        public const string StockOutCreate = "STOCKOUT_CREATE";
        public const string StockOutCancel = "STOCKOUT_CANCEL";
        public const string InventoryView = "INVENTORY_VIEW";
        public const string InventoryCreate = "INVENTORY_CREATE";
        public const string AdjustCreate = "ADJUST_CREATE";
        public const string StockLogView = "STOCKLOG_VIEW";

        public const string RepairView = "REPAIR_VIEW";
        public const string RepairCreate = "REPAIR_CREATE";
        public const string RepairDiagnose = "REPAIR_DIAGNOSE";
        public const string RepairApprove = "REPAIR_APPROVE";
        public const string RepairAssign = "REPAIR_ASSIGN";
        public const string RepairProgress = "REPAIR_PROGRESS";
        public const string RepairComplete = "REPAIR_COMPLETE";
        public const string RepairDeliver = "REPAIR_DELIVER";
        public const string RepairCancel = "REPAIR_CANCEL";

        public const string InvoiceView = "INVOICE_VIEW";
        public const string InvoicePrint = "INVOICE_PRINT";
        public const string InvoiceVoid = "INVOICE_VOID";

        public const string PaymentView = "PAYMENT_VIEW";
        public const string PaymentCreate = "PAYMENT_CREATE";
        public const string PaymentRefund = "PAYMENT_REFUND";

        public const string AppointmentView = "APPOINTMENT_VIEW";
        public const string AppointmentEdit = "APPOINTMENT_EDIT";

        public const string PromotionView = "PROMOTION_VIEW";
        public const string PromotionCreate = "PROMOTION_CREATE";
        public const string PromotionApprove = "PROMOTION_APPROVE";
        public const string PromotionDelete = "PROMOTION_DELETE";

        public const string EmployeeView = "EMPLOYEE_VIEW";
        public const string EmployeeCreate = "EMPLOYEE_CREATE";
        public const string EmployeeEdit = "EMPLOYEE_EDIT";
        public const string EmployeeDelete = "EMPLOYEE_DELETE";

        public const string AttendanceView = "ATTENDANCE_VIEW";
        public const string AttendanceCreate = "ATTENDANCE_CREATE";

        public const string SalaryView = "SALARY_VIEW";
        public const string SalaryCalc = "SALARY_CALC";
        public const string SalaryPay = "SALARY_PAY";

        public const string ReportView = "REPORT_VIEW";
        public const string ReportExport = "REPORT_EXPORT";

        public const string StatisticView = "STATISTIC_VIEW";

        public const string UserView = "USER_VIEW";
        public const string UserCreate = "USER_CREATE";
        public const string UserEdit = "USER_EDIT";
        public const string UserLock = "USER_LOCK";

        public const string RoleView = "ROLE_VIEW";
        public const string RoleEdit = "ROLE_EDIT";

        public const string SettingView = "SETTING_VIEW";
        public const string SettingEdit = "SETTING_EDIT";

        public const string BackupCreate = "BACKUP_CREATE";
        public const string BackupRestore = "BACKUP_RESTORE";

        public const string LogView = "LOG_VIEW";
    }
}
