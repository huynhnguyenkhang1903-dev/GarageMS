using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// CustomerDal - Truy xuất dữ liệu khách hàng.
    /// </summary>
    public class CustomerDal : BaseRepository
    {
        public List<Customer> Search(string keyword = null)
        {
            return QueryList<Customer>(
                @"SELECT * FROM dbo.vw_Customers
                  WHERE IsActive = 1
                    AND (@kw IS NULL OR FullName LIKE '%' + @kw + '%'
                         OR Phone LIKE '%' + @kw + '%' OR Email LIKE '%' + @kw + '%'
                         OR Code LIKE '%' + @kw + '%' OR IdNumber LIKE '%' + @kw + '%')
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public List<Customer> GetAllIncludingInactive(string keyword = null)
        {
            return QueryList<Customer>(
                @"SELECT * FROM dbo.vw_Customers
                  WHERE (@kw IS NULL OR FullName LIKE '%' + @kw + '%'
                         OR Phone LIKE '%' + @kw + '%' OR Email LIKE '%' + @kw + '%'
                         OR Code LIKE '%' + @kw + '%')
                  ORDER BY Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public Customer GetById(int id)
        {
            return QuerySingle<Customer>("SELECT * FROM dbo.vw_Customers WHERE Id=@id", P("@id", id));
        }

        public Customer GetByPhone(string phone)
        {
            return QuerySingle<Customer>("SELECT * FROM dbo.vw_Customers WHERE Phone=@p", P("@p", phone));
        }

        public string GetNextCode()
        {
            return GetCode("Customer");
        }

        public string GetCode(string seqName)
        {
            return Common.Data.DbHelper.GetNextCode(seqName);
        }

        /// <summary>
        /// Lưu khách hàng (thêm mới hoặc cập nhật). Kiểm tra trùng lặp trước.
        /// Trả về Id.
        /// </summary>
        public int Save(Customer c)
        {
            // Kiểm tra trùng lặp
            var dup = QuerySingle<Customer>(
                @"SELECT TOP 1 Id FROM dbo.Customers
                  WHERE (Phone = @phone OR (IdNumber IS NOT NULL AND IdNumber = @idn))
                    AND Id <> @id",
                P("@phone", c.Phone), P("@idn", c.IdNumber), P("@id", c.Id));
            if (dup != null)
            {
                var msg = dup.Phone == c.Phone && !string.IsNullOrEmpty(c.Phone)
                    ? "Số điện thoại đã tồn tại"
                    : "Số CCCD đã tồn tại";
                throw new System.Exception(msg + " (khách hàng " + (GetById(dup.Id)?.FullName ?? "") + ")");
            }

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Customers (Code, FullName, Gender, Birthday, Phone, Email, Address, IdNumber, MembershipRankId, Note, IsActive, CreatedBy)
                    VALUES (@code, @fullname, @gender, @birthday, @phone, @email, @address, @idn, @rank, @note, 1, @by);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Customers SET FullName=@fullname, Gender=@gender, Birthday=@birthday,
                        Phone=@phone, Email=@email, Address=@address, IdNumber=@idn,
                        MembershipRankId=@rank, Note=@note, UpdatedAt=GETDATE(), UpdatedBy=@by
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", c.Id), P("@code", c.Code), P("@fullname", c.FullName), P("@gender", c.Gender),
                P("@birthday", c.Birthday), P("@phone", c.Phone), P("@email", c.Email),
                P("@address", c.Address), P("@idn", c.IdNumber), P("@rank", c.MembershipRankId),
                P("@note", c.Note), P("@by", c.CreatedBy));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Customers SET IsActive=0 WHERE Id=@id", P("@id", id));
        }

        public void Restore(int id)
        {
            Execute("UPDATE dbo.Customers SET IsActive=1 WHERE Id=@id", P("@id", id));
        }

        // ==================== HẠNG THÀNH VIÊN ====================

        public List<MembershipRank> GetAllRanks()
        {
            return QueryList<MembershipRank>("SELECT * FROM dbo.MembershipRanks WHERE IsActive=1 ORDER BY MinPoints");
        }

        // ==================== CÔNG NỢ ====================

        public List<CustomerDebtTransaction> GetDebtTransactions(int customerId)
        {
            return QueryList<CustomerDebtTransaction>(
                "SELECT * FROM dbo.CustomerDebtTransactions WHERE CustomerId=@id ORDER BY TransactionDate DESC, Id DESC",
                P("@id", customerId));
        }

        public List<Customer> GetDebtCustomers()
        {
            return QueryList<Customer>(
                @"SELECT Id, Code, FullName, Phone, Email, Address, RankName, DebtAmount FROM dbo.vw_CustomerDebt
                  ORDER BY DebtAmount DESC");
        }

        /// <summary>
        /// Điều chỉnh công nợ thủ công (thu nợ trực tiếp không qua hóa đơn).
        /// </summary>
        public void AdjustDebt(int customerId, decimal creditAmount, string note, string createdBy)
        {
            var balance = Scalar(
                "SELECT ISNULL(DebtAmount,0) FROM dbo.Customers WHERE Id=@id", P("@id", customerId));
            var b = balance == null ? 0 : System.Convert.ToDecimal(balance);
            var after = b - creditAmount;
            if (after < 0) after = 0;

            Execute(
                @"UPDATE dbo.Customers SET DebtAmount = @after WHERE Id=@id;
                  INSERT INTO dbo.CustomerDebtTransactions (CustomerId, TransactionDate, Type, DebitAmount, CreditAmount, BalanceAfter, Note, CreatedBy)
                  VALUES (@id, GETDATE(), N'ADJUST', 0, @credit, @after, @note, @by);",
                P("@id", customerId), P("@after", after), P("@credit", creditAmount),
                P("@note", note), P("@by", createdBy));
        }
    }
}
