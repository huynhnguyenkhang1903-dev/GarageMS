using System;

namespace GarageMS.DTO
{
    // ============ CẤU HÌNH HỆ THỐNG ============
    public class SystemConfig : BaseDto
    {
        public string ConfigKey { get; set; }
        public string ConfigValue { get; set; }
        public string Description { get; set; }
        public string DataType { get; set; }
        public bool IsEncrypted { get; set; }
    }

    // ============ NHẬT KÝ HỆ THỐNG ============
    public class SystemLog : BaseDto
    {
        public int? UserId { get; set; }
        public string Username { get; set; }
        public string Action { get; set; }
        public string Module { get; set; }
        public string TableName { get; set; }
        public string RecordId { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string IpAddress { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    // ============ THÔNG BÁO ============
    public class Notification : BaseDto
    {
        public int? UserId { get; set; }
        public string UserName { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string NotificationType { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public string LinkTo { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    // ============ THÔNG TIN GARA ============
    public class GarageInfo : BaseDto
    {
        public string Name { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string Hotline { get; set; }
        public string Email { get; set; }
        public string TaxCode { get; set; }
        public string Website { get; set; }
        public string Slogan { get; set; }
        public string LogoPath { get; set; }
        public string BankAccount { get; set; }
        public string BankName { get; set; }
        public string BankBranch { get; set; }
        public string InvoiceFooter { get; set; }
        public string RegistrationNo { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    // ============ LỊCH SỬ SAO LƯU ============
    public class BackupLog : BaseDto
    {
        public string BackupType { get; set; }
        public string FilePath { get; set; }
        public string DatabaseName { get; set; }
        public decimal SizeMB { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
    }

    // ============ CHUỖI SINH MÃ ============
    public class Sequence : BaseDto
    {
        public string SeqName { get; set; }
        public string Prefix { get; set; }
        public int CurrentValue { get; set; }
        public int MinLength { get; set; }
    }
}
