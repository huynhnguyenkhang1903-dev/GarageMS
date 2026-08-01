using System;

namespace GarageMS.DTO
{
    /// <summary>
    /// Promotion - Khuyến mãi: khách hàng tạo đề xuất (PENDING), admin duyệt/từ chối.
    /// </summary>
    public class Promotion : BaseDto
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public decimal DiscountPercent { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; }
        public int? ProposedByCustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string RejectReason { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CreatedAt { get; set; }

        public string StatusDisplay
        {
            get
            {
                switch (Status)
                {
                    case "PENDING": return "Chờ duyệt";
                    case "APPROVED": return "Đã duyệt";
                    case "REJECTED": return "Từ chối";
                    case "CANCELLED": return "Đã hủy";
                    default: return Status;
                }
            }
        }

        public string DiscountDisplay
        {
            get { return DiscountPercent.ToString("0.#") + "%"; }
        }
    }
}
