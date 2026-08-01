using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// InvoiceDal - Hóa đơn, chi tiết hóa đơn, thanh toán, phương thức thanh toán.
    /// </summary>
    public class InvoiceDal : BaseRepository
    {
        // ==================== HÓA ĐƠN ====================

        public List<Invoice> Search(string keyword = null, string status = null,
                                    int? customerId = null, System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<Invoice>(
                @"SELECT * FROM dbo.vw_Invoices
                  WHERE (@kw IS NULL OR Code LIKE '%' + @kw + '%' OR CustomerName LIKE '%' + @kw + '%'
                         OR PlateNumber LIKE '%' + @kw + '%' OR CustomerPhone LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR Status = @st)
                    AND (@cus IS NULL OR CustomerId = @cus)
                    AND (@from IS NULL OR InvoiceDate >= @from)
                    AND (@to IS NULL OR InvoiceDate < DATEADD(DAY, 1, @to))
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@st", status),
                P("@cus", customerId), P("@from", from), P("@to", to));
        }

        public Invoice GetById(int id)
        {
            return QuerySingle<Invoice>("SELECT * FROM dbo.vw_Invoices WHERE Id=@id", P("@id", id));
        }

        public Invoice GetByRepairOrder(int repairOrderId)
        {
            return QuerySingle<Invoice>("SELECT * FROM dbo.vw_Invoices WHERE RepairOrderId=@id", P("@id", repairOrderId));
        }

        public List<InvoiceItem> GetItems(int invoiceId)
        {
            return QueryList<InvoiceItem>(
                "SELECT * FROM dbo.vw_InvoiceItems WHERE InvoiceId=@id ORDER BY Id", P("@id", invoiceId));
        }

        public void UpdateDiscount(int invoiceId, decimal discountAmount)
        {
            Execute(
                @"UPDATE dbo.Invoices SET DiscountAmount=@d, TaxAmount=(TotalAmount-@d)*TaxPercent/100,
                   TotalAmount=TotalAmount-@d+((TotalAmount-@d)*TaxPercent/100)
                  WHERE Id=@id",
                P("@id", invoiceId), P("@d", discountAmount));
        }

        public void UpdateInfo(int invoiceId, decimal discountAmount, string note)
        {
            Execute(
                @"UPDATE dbo.Invoices SET DiscountAmount=@d, Note=@note,
                   TaxAmount=(SubTotal-@d)*TaxPercent/100,
                   TotalAmount=(SubTotal-@d)+((SubTotal-@d)*TaxPercent/100)
                  WHERE Id=@id",
                P("@id", invoiceId), P("@d", discountAmount), P("@note", note));
        }

        public void Void(int id, string voidedBy)
        {
            Execute(
                @"UPDATE dbo.Invoices SET Status=N'VOID', VoidedAt=GETDATE(), VoidedBy=@by WHERE Id=@id",
                P("@id", id), P("@by", voidedBy));
        }

        // ==================== THANH TOÁN ====================

        public List<PaymentMethod> GetAllPaymentMethods()
        {
            return QueryList<PaymentMethod>("SELECT * FROM dbo.PaymentMethods WHERE IsActive=1 ORDER BY Id");
        }

        public List<Payment> GetPaymentsByInvoice(int invoiceId)
        {
            return QueryList<Payment>(
                @"SELECT p.*, i.Code AS InvoiceCode, pm.Name AS PaymentMethodName, c.FullName AS CustomerName
                  FROM dbo.Payments p
                  JOIN dbo.Invoices i ON i.Id = p.InvoiceId
                  JOIN dbo.PaymentMethods pm ON pm.Id = p.PaymentMethodId
                  LEFT JOIN dbo.Customers c ON c.Id = i.CustomerId
                  WHERE p.InvoiceId=@id ORDER BY p.Id",
                P("@id", invoiceId));
        }

        public List<Payment> SearchPayments(string keyword = null, System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<Payment>(
                @"SELECT p.*, i.Code AS InvoiceCode, pm.Name AS PaymentMethodName, c.FullName AS CustomerName
                  FROM dbo.Payments p
                  JOIN dbo.Invoices i ON i.Id = p.InvoiceId
                  JOIN dbo.PaymentMethods pm ON pm.Id = p.PaymentMethodId
                  LEFT JOIN dbo.Customers c ON c.Id = i.CustomerId
                  WHERE p.Status=N'SUCCESS'
                    AND (@kw IS NULL OR p.Code LIKE '%' + @kw + '%' OR i.Code LIKE '%' + @kw + '%'
                         OR c.FullName LIKE '%' + @kw + '%')
                    AND (@from IS NULL OR p.PaymentDate >= @from)
                    AND (@to IS NULL OR p.PaymentDate < DATEADD(DAY, 1, @to))
                  ORDER BY p.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword), P("@from", from), P("@to", to));
        }

        /// <summary>
        /// Thu tiền hóa đơn (kiểm tra không vượt quá số nợ trong SP). Trả về Id thanh toán.
        /// </summary>
        public int AddPayment(int invoiceId, int paymentMethodId, decimal amount,
                              string reference, string note, string createdBy)
        {
            return DbHelper.ExecuteProcReturnId("sp_AddPayment",
                P("@InvoiceId", invoiceId), P("@PaymentMethodId", paymentMethodId),
                P("@Amount", amount), P("@Reference", reference), P("@Note", note),
                P("@CreatedBy", createdBy),
                P("@PaymentId", System.Data.SqlDbType.Int, System.Data.ParameterDirection.Output));
        }

        public void DeletePayment(int paymentId)
        {
            Execute("UPDATE dbo.Payments SET Status=N'CANCELLED' WHERE Id=@id", P("@id", paymentId));
        }

        // ==================== LỊCH HẸN ====================

        public List<Appointment> SearchAppointments(string keyword = null, string status = null,
                                                    int? customerId = null,
                                                    System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<Appointment>(
                @"SELECT a.*, c.FullName AS CustomerName, c.Phone AS CustomerPhone, v.PlateNumber
                  FROM dbo.Appointments a
                  LEFT JOIN dbo.Customers c ON c.Id = a.CustomerId
                  LEFT JOIN dbo.Vehicles v ON v.Id = a.VehicleId
                  WHERE (@kw IS NULL OR a.Code LIKE '%' + @kw + '%' OR c.FullName LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR a.Status = @st)
                    AND (@cus IS NULL OR a.CustomerId = @cus)
                    AND (@from IS NULL OR a.AppointmentDate >= @from)
                    AND (@to IS NULL OR a.AppointmentDate < DATEADD(DAY, 1, @to))
                  ORDER BY a.AppointmentDate DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword),
                P("@st", string.IsNullOrEmpty(status) ? null : status),
                P("@cus", customerId),
                P("@from", from), P("@to", to));
        }

        public int SaveAppointment(Appointment a)
        {
            var code = a.Id == 0 ? Common.Data.DbHelper.GetNextCode("Appointment") : null;
            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Appointments (Code, CustomerId, VehicleId, AppointmentDate, Reason, Status, Note, CreatedBy)
                    VALUES (@code, @cus, @ve, @date, @reason, @st, @note, @by);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Appointments SET AppointmentDate=@date, Reason=@reason, Status=@st, Note=@note
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", a.Id), P("@code", code), P("@cus", a.CustomerId), P("@ve", a.VehicleId),
                P("@date", a.AppointmentDate), P("@reason", a.Reason), P("@st", a.Status),
                P("@note", a.Note), P("@by", a.CreatedBy));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }
    }
}
