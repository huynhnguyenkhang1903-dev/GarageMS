using System;

namespace GarageMS.DTO
{
    /// <summary>
    /// Lớp cơ sở cho mọi DTO có khóa chính tự tăng.
    /// </summary>
    public abstract class BaseDto
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// Lớp cơ sở cho các DTO có thông tin thời gian tạo/cập nhật.
    /// </summary>
    public abstract class AuditDto : BaseDto
    {
        public DateTime? CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
    }
}
