using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// CustomerService - Nghiệp vụ khách hàng và công nợ.
    /// </summary>
    public class CustomerService
    {
        private readonly CustomerDal _dal = new CustomerDal();

        public List<Customer> Search(string keyword = null) => _dal.Search(keyword);

        public List<Customer> GetAllIncludingInactive(string keyword = null) => _dal.GetAllIncludingInactive(keyword);

        public Customer GetById(int id) => _dal.GetById(id);

        public Customer GetByPhone(string phone) => _dal.GetByPhone(phone);

        public string GetNextCode() => _dal.GetNextCode();

        public List<MembershipRank> GetRanks() => _dal.GetAllRanks();

        public OperationResult Save(Customer c)
        {
            if (!Validator.IsRequired(c.FullName))
                return OperationResult.Fail("Vui lòng nhập họ tên khách hàng.");
            if (!Validator.IsRequired(c.Phone))
                return OperationResult.Fail("Vui lòng nhập số điện thoại.");
            if (!Validator.IsPhone(c.Phone))
                return OperationResult.Fail("Số điện thoại không hợp lệ.");
            if (!string.IsNullOrEmpty(c.Email) && !Validator.IsEmail(c.Email))
                return OperationResult.Fail("Email không hợp lệ.");
            if (string.IsNullOrEmpty(c.Code))
                c.Code = GetNextCode();
            if (c.CreatedBy == null)
                c.CreatedBy = SessionContext.CurrentUsername;

            try
            {
                var id = _dal.Save(c);
                DbHelper.Log("SAVE", "Customer", "Customers", id.ToString(),
                    null, c.FullName);
                return OperationResult.Ok("Đã lưu khách hàng " + c.FullName + ".", id);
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
                DbHelper.Log("DELETE", "Customer", "Customers", id.ToString());
                return OperationResult.Ok("Đã xóa khách hàng.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== CÔNG NỢ ====================

        public List<CustomerDebtTransaction> GetDebtTransactions(int customerId) => _dal.GetDebtTransactions(customerId);

        public List<Customer> GetDebtCustomers() => _dal.GetDebtCustomers();

        public OperationResult AdjustDebt(int customerId, decimal creditAmount, string note)
        {
            if (creditAmount <= 0)
                return OperationResult.Fail("Số tiền phải lớn hơn 0.");
            try
            {
                _dal.AdjustDebt(customerId, creditAmount, note, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã điều chỉnh công nợ.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
