using System;
using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// InvoiceService - Nghiệp vụ hóa đơn, chi tiết hóa đơn, thanh toán, lịch hẹn.
    /// </summary>
    public class InvoiceService
    {
        private readonly InvoiceDal _dal = new InvoiceDal();

        public List<Invoice> Search(string keyword = null, string status = null,
                                    int? customerId = null, DateTime? from = null, DateTime? to = null)
            => _dal.Search(keyword, status, customerId, from, to);

        public Invoice GetById(int id) => _dal.GetById(id);

        public Invoice GetByRepairOrder(int roId) => _dal.GetByRepairOrder(roId);

        public List<InvoiceItem> GetItems(int invoiceId) => _dal.GetItems(invoiceId);

        public OperationResult Void(int id)
        {
            try
            {
                _dal.Void(id, SessionContext.CurrentUsername);
                return OperationResult.Ok("Đã hủy hóa đơn.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult UpdateInfo(int invoiceId, decimal discountAmount, string note)
        {
            if (discountAmount < 0) return OperationResult.Fail("Chiết khấu không được âm.");
            try
            {
                _dal.UpdateInfo(invoiceId, discountAmount, note);
                DbHelper.Log("UPDATE", "Invoice", "Invoices", invoiceId.ToString());
                return OperationResult.Ok("Đã cập nhật hóa đơn.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== THANH TOÁN ====================

        public List<PaymentMethod> GetPaymentMethods() => _dal.GetAllPaymentMethods();

        public List<Payment> GetPaymentsByInvoice(int invoiceId) => _dal.GetPaymentsByInvoice(invoiceId);

        public List<Payment> SearchPayments(string keyword = null, DateTime? from = null, DateTime? to = null)
            => _dal.SearchPayments(keyword, from, to);

        public OperationResult AddPayment(int invoiceId, int paymentMethodId, decimal amount,
                                          string reference = null, string note = null)
        {
            if (amount <= 0) return OperationResult.Fail("Số tiền phải lớn hơn 0.");
            if (paymentMethodId <= 0) return OperationResult.Fail("Vui lòng chọn phương thức thanh toán.");

            try
            {
                var id = _dal.AddPayment(invoiceId, paymentMethodId, amount, reference, note, SessionContext.CurrentUsername);
                DbHelper.Log("PAYMENT", "Invoice", "Payments", id.ToString());
                return OperationResult.Ok("Thu tiền thành công.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult DeletePayment(int paymentId)
        {
            try
            {
                _dal.DeletePayment(paymentId);
                return OperationResult.Ok("Đã hủy phiếu thu.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== LỊCH HẸN ====================

        public List<Appointment> SearchAppointments(string keyword = null, string status = null,
                                                    int? customerId = null,
                                                    DateTime? from = null, DateTime? to = null)
            => _dal.SearchAppointments(keyword, status, customerId, from, to);

        public OperationResult SaveAppointment(Appointment a)
        {
            if (a.CustomerId <= 0) return OperationResult.Fail("Vui lòng chọn khách hàng.");
            if (!a.AppointmentDate.HasValue) return OperationResult.Fail("Vui lòng chọn thời gian hẹn.");
            a.CreatedBy = SessionContext.CurrentUsername;
            try
            {
                var id = _dal.SaveAppointment(a);
                return OperationResult.Ok("Đã lưu lịch hẹn.", id);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
