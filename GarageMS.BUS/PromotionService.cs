using System;
using System.Collections.Generic;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// PromotionService - Nghiệp vụ khuyến mãi: đề xuất, duyệt/từ chối, xóa.
    /// </summary>
    public class PromotionService
    {
        private readonly PromotionDal _dal = new PromotionDal();

        public List<Promotion> Search(string keyword = null, string status = null, int? customerId = null)
            => _dal.Search(keyword, status, customerId);

        public Promotion GetById(int id) => _dal.GetById(id);

        public OperationResult Create(Promotion p)
        {
            if (!SessionContext.HasPermission(Perm.PromotionCreate))
                return OperationResult.Fail("Bạn không có quyền tạo khuyến mãi.");
            if (string.IsNullOrWhiteSpace(p.Title)) return OperationResult.Fail("Vui lòng nhập tiêu đề khuyến mãi.");
            if (p.DiscountPercent <= 0 || p.DiscountPercent > 100) return OperationResult.Fail("Chiết khấu phải từ 1% đến 100%.");
            if (!p.StartDate.HasValue || !p.EndDate.HasValue) return OperationResult.Fail("Vui lòng chọn ngày hiệu lực.");
            if (p.EndDate.Value < p.StartDate.Value) return OperationResult.Fail("Ngày kết thúc phải sau ngày bắt đầu.");

            p.CreatedBy = SessionContext.CurrentUsername;
            try
            {
                var id = _dal.Create(p);
                DbHelper.Log("PROMOTION", "Promotion", "Promotions", id.ToString());
                return OperationResult.Ok("Đã tạo đề xuất khuyến mãi.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Approve(int id)
        {
            if (!SessionContext.HasPermission(Perm.PromotionApprove))
                return OperationResult.Fail("Bạn không có quyền duyệt khuyến mãi.");
            try
            {
                _dal.Approve(id, SessionContext.CurrentUsername);
                DbHelper.Log("APPROVE", "Promotion", "Promotions", id.ToString());
                return OperationResult.Ok("Đã duyệt khuyến mãi.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Reject(int id, string reason)
        {
            if (!SessionContext.HasPermission(Perm.PromotionApprove))
                return OperationResult.Fail("Bạn không có quyền duyệt khuyến mãi.");
            try
            {
                _dal.Reject(id, SessionContext.CurrentUsername, reason);
                DbHelper.Log("REJECT", "Promotion", "Promotions", id.ToString());
                return OperationResult.Ok("Đã từ chối khuyến mãi.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Delete(int id)
        {
            if (!SessionContext.HasPermission(Perm.PromotionDelete))
                return OperationResult.Fail("Bạn không có quyền xóa khuyến mãi.");
            try
            {
                _dal.Delete(id);
                DbHelper.Log("DELETE", "Promotion", "Promotions", id.ToString());
                return OperationResult.Ok("Đã xóa khuyến mãi.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
