using System.Collections.Generic;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// PromotionDal - Khuyến mãi: đề xuất của khách hàng, duyệt/từ chối bởi admin.
    /// </summary>
    public class PromotionDal : BaseRepository
    {
        public List<Promotion> Search(string keyword = null, string status = null, int? customerId = null)
        {
            return QueryList<Promotion>(
                @"SELECT p.*, c.FullName AS CustomerName
                  FROM dbo.Promotions p
                  LEFT JOIN dbo.Customers c ON c.Id = p.ProposedByCustomerId
                  WHERE (@kw IS NULL OR p.Code LIKE '%' + @kw + '%' OR p.Title LIKE '%' + @kw + '%'
                         OR c.FullName LIKE '%' + @kw + '%')
                    AND (@st IS NULL OR p.Status = @st)
                    AND (@cus IS NULL OR p.ProposedByCustomerId = @cus)
                  ORDER BY p.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword),
                P("@st", string.IsNullOrEmpty(status) ? null : status),
                P("@cus", customerId));
        }

        public Promotion GetById(int id)
        {
            return QuerySingle<Promotion>(
                @"SELECT p.*, c.FullName AS CustomerName
                  FROM dbo.Promotions p
                  LEFT JOIN dbo.Customers c ON c.Id = p.ProposedByCustomerId
                  WHERE p.Id=@id", P("@id", id));
        }

        public int Create(Promotion p)
        {
            var code = DbHelper.GetNextCode("Promotion");
            var dt = Query(
                @"INSERT INTO dbo.Promotions (Code, Title, Description, DiscountPercent, StartDate, EndDate,
                                              Status, ProposedByCustomerId, Note, CreatedBy)
                  VALUES (@code, @title, @des, @disc, @start, @end, @st, @cus, @note, @by);
                  SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;",
                P("@code", code), P("@title", p.Title), P("@des", p.Description),
                P("@disc", p.DiscountPercent), P("@start", p.StartDate), P("@end", p.EndDate),
                P("@st", p.Status), P("@cus", p.ProposedByCustomerId), P("@note", p.Note), P("@by", p.CreatedBy));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Approve(int id, string approvedBy)
        {
            Execute(
                @"UPDATE dbo.Promotions SET Status=N'APPROVED', ApprovedBy=@by, ApprovedAt=SYSUTCDATETIME(),
                   RejectReason=NULL, UpdatedAt=SYSUTCDATETIME(), UpdatedBy=@by WHERE Id=@id",
                P("@id", id), P("@by", approvedBy));
        }

        public void Reject(int id, string approvedBy, string reason)
        {
            Execute(
                @"UPDATE dbo.Promotions SET Status=N'REJECTED', ApprovedBy=@by, ApprovedAt=SYSUTCDATETIME(),
                   RejectReason=@reason, UpdatedAt=SYSUTCDATETIME(), UpdatedBy=@by WHERE Id=@id",
                P("@id", id), P("@by", approvedBy), P("@reason", reason));
        }

        public void Delete(int id)
        {
            Execute("DELETE FROM dbo.Promotions WHERE Id=@id", P("@id", id));
        }
    }
}
