using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// SupplierService - Nghiệp vụ nhà cung cấp.
    /// </summary>
    public class SupplierService
    {
        private readonly SupplierDal _dal = new SupplierDal();

        public List<Supplier> Search(string keyword = null) => _dal.Search(keyword);

        public List<Supplier> GetAllIncludingInactive() => _dal.GetAllIncludingInactive();

        public Supplier GetById(int id) => _dal.GetById(id);

        public OperationResult Save(Supplier s)
        {
            if (!Validator.IsRequired(s.Code) || !Validator.IsRequired(s.Name))
                return OperationResult.Fail("Mã và tên nhà cung cấp là bắt buộc.");
            if (!string.IsNullOrEmpty(s.Email) && !Validator.IsEmail(s.Email))
                return OperationResult.Fail("Email không hợp lệ.");

            try
            {
                var id = _dal.Save(s);
                DbHelper.Log("SAVE", "Supplier", "Suppliers", id.ToString(), null, s.Name);
                return OperationResult.Ok("Đã lưu nhà cung cấp " + s.Name + ".", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Delete(int id)
        {
            try
            {
                _dal.Delete(id);
                return OperationResult.Ok("Đã xóa nhà cung cấp.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
