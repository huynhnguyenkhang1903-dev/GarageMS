using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// ServiceCatalogService - Nghiệp vụ dịch vụ và nhóm dịch vụ.
    /// </summary>
    public class ServiceCatalogService
    {
        private readonly ServiceDal _dal = new ServiceDal();

        public List<Service> Search(string keyword = null, int? customerId = null) => _dal.Search(keyword, customerId);

        public List<Service> GetAllIncludingInactive() => _dal.GetAllIncludingInactive();

        public Service GetById(int id) => _dal.GetById(id);

        public List<ServiceCategory> GetCategories() => _dal.GetAllCategories();

        public OperationResult Save(Service s)
        {
            if (!Validator.IsRequired(s.Code) || !Validator.IsRequired(s.Name))
                return OperationResult.Fail("Mã và tên dịch vụ là bắt buộc.");
            if (s.Price < 0 || s.Cost < 0)
                return OperationResult.Fail("Giá không được âm.");

            try
            {
                var id = _dal.Save(s);
                DbHelper.Log("SAVE", "Service", "Services", id.ToString(), null, s.Name);
                return OperationResult.Ok("Đã lưu dịch vụ " + s.Name + ".", id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult Delete(int id)
        {
            try
            {
                _dal.Delete(id);
                return OperationResult.Ok("Đã xóa dịch vụ.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
