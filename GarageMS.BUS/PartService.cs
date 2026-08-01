using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// PartService - Nghiệp vụ phụ tùng, danh mục, đơn vị tính, tồn kho, barcode.
    /// </summary>
    public class PartService
    {
        private readonly PartDal _dal = new PartDal();

        public List<Part> Search(string keyword = null, bool inStockOnly = false, int? customerId = null) => _dal.Search(keyword, inStockOnly, customerId);

        public List<Part> GetAllIncludingInactive(string keyword = null) => _dal.GetAllIncludingInactive(keyword);

        public Part GetById(int id) => _dal.GetById(id);

        public Part GetByBarcode(string barcode) => _dal.GetByBarcode(barcode);

        public List<PartCategory> GetCategories() => _dal.GetAllCategories();

        public List<Unit> GetUnits() => _dal.GetAllUnits();

        public List<Part> GetLowStockItems() => _dal.GetLowStockItems();

        public OperationResult Save(Part p)
        {
            if (!Validator.IsRequired(p.Code) || !Validator.IsRequired(p.Name))
                return OperationResult.Fail("Mã và tên phụ tùng là bắt buộc.");
            if (p.CostPrice < 0 || p.SalePrice < 0)
                return OperationResult.Fail("Giá không được âm.");

            try
            {
                var id = _dal.Save(p);
                DbHelper.Log("SAVE", "Part", "Parts", id.ToString(), null, p.Name);
                return OperationResult.Ok("Đã lưu phụ tùng " + p.Name + ".", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Delete(int id)
        {
            try
            {
                _dal.Delete(id);
                return OperationResult.Ok("Đã xóa phụ tùng.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        /// <summary>
        /// Tự sinh barcode (Code128) cho phụ tùng nếu chưa có.
        /// </summary>
        public OperationResult GenerateBarcode(Part p)
        {
            if (string.IsNullOrEmpty(p.Barcode))
            {
                p.Barcode = "PT" + p.Id.ToString("D8");
                _dal.Save(p);
            }
            return OperationResult.Ok("Barcode: " + p.Barcode);
        }
    }
}
