using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// ServiceDal - Dịch vụ và nhóm dịch vụ.
    /// </summary>
    public class ServiceDal : BaseRepository
    {
        public List<Service> Search(string keyword = null, int? customerId = null)
        {
            return QueryList<Service>(
                @"SELECT s.*, c.Name AS CategoryName FROM dbo.Services s
                  LEFT JOIN dbo.ServiceCategories c ON c.Id = s.CategoryId
                  WHERE s.IsActive = 1
                    AND (@cus IS NULL OR EXISTS (
                        SELECT 1 FROM dbo.RepairOrderServices ros
                        JOIN dbo.RepairOrders ro ON ro.Id = ros.RepairOrderId
                        WHERE ros.ServiceId = s.Id AND ro.CustomerId = @cus))
                    AND (@kw IS NULL OR s.Name LIKE '%' + @kw + '%'
                         OR s.Code LIKE '%' + @kw + '%' OR c.Name LIKE '%' + @kw + '%')
                  ORDER BY s.Id",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword),
                P("@cus", customerId));
        }

        public List<Service> GetAllIncludingInactive()
        {
            return QueryList<Service>(
                @"SELECT s.*, c.Name AS CategoryName FROM dbo.Services s
                  LEFT JOIN dbo.ServiceCategories c ON c.Id = s.CategoryId ORDER BY s.Id");
        }

        public Service GetById(int id)
        {
            return QuerySingle<Service>(
                @"SELECT s.*, c.Name AS CategoryName FROM dbo.Services s
                  LEFT JOIN dbo.ServiceCategories c ON c.Id = s.CategoryId WHERE s.Id=@id",
                P("@id", id));
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            return ToBool(Scalar("SELECT 1 FROM dbo.Services WHERE Code=@c AND Id<>@id",
                P("@c", code), P("@id", excludeId)));
        }

        public int Save(Service s)
        {
            if (CodeExists(s.Code, s.Id))
                throw new System.Exception("Mã dịch vụ đã tồn tại.");

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Services (Code, Name, CategoryId, Price, Cost, DurationMinutes, Description, WarrantyMonths, IsActive)
                    VALUES (@c, @n, @cat, @price, @cost, @dur, @desc, @warr, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Services SET Code=@c, Name=@n, CategoryId=@cat, Price=@price,
                        Cost=@cost, DurationMinutes=@dur, Description=@desc, WarrantyMonths=@warr, IsActive=@act
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", s.Id), P("@c", s.Code), P("@n", s.Name), P("@cat", s.CategoryId),
                P("@price", s.Price), P("@cost", s.Cost), P("@dur", s.DurationMinutes),
                P("@desc", s.Description), P("@warr", s.WarrantyMonths), P("@act", s.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Services SET IsActive=0 WHERE Id=@id", P("@id", id));
        }

        // ==================== NHÓM DỊCH VỤ ====================

        public List<ServiceCategory> GetAllCategories()
        {
            return QueryList<ServiceCategory>("SELECT * FROM dbo.ServiceCategories WHERE IsActive=1 ORDER BY Name");
        }
    }
}
