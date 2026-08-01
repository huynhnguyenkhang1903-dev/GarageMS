using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// VehicleService - Nghiệp vụ xe, hãng xe, dòng xe, lịch sử bảo dưỡng.
    /// </summary>
    public class VehicleService
    {
        private readonly VehicleDal _dal = new VehicleDal();

        public List<Vehicle> Search(string keyword = null, int? customerId = null) => _dal.Search(keyword, customerId);

        public Vehicle GetById(int id) => _dal.GetById(id);

        public List<Vehicle> GetByCustomer(int customerId) => _dal.GetByCustomer(customerId);

        public List<VehicleBrand> GetBrands() => _dal.GetAllBrands();

        public List<VehicleModel> GetModels(int? brandId = null)
            => brandId.HasValue ? _dal.GetModelsByBrand(brandId.Value) : _dal.GetAllModels();

        public List<RepairOrder> GetServiceHistory(int vehicleId) => _dal.GetVehicleServiceHistory(vehicleId);

        public OperationResult Save(Vehicle v)
        {
            if (!Validator.IsRequired(v.PlateNumber))
                return OperationResult.Fail("Vui lòng nhập biển số xe.");
            if (v.CustomerId <= 0)
                return OperationResult.Fail("Vui lòng chọn khách hàng.");
            if (!string.IsNullOrEmpty(v.VIN) && !Validator.IsVin(v.VIN))
                return OperationResult.Fail("VIN phải đúng 17 ký tự (không gồm I, O, Q).");
            if (v.CreatedBy == null)
                v.CreatedBy = SessionContext.CurrentUsername;

            try
            {
                var id = _dal.Save(v);
                DbHelper.Log("SAVE", "Vehicle", "Vehicles", id.ToString(), null, v.PlateNumber);
                return OperationResult.Ok("Đã lưu xe " + v.PlateNumber + ".", id);
            }
            catch (System.Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        public OperationResult Delete(int id)
        {
            try
            {
                _dal.Delete(id);
                return OperationResult.Ok("Đã xóa xe.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
