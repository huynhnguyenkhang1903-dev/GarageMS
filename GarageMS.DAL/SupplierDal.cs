using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// SupplierDal - Nhà cung cấp.
    /// </summary>
    public class SupplierDal : BaseRepository
    {
        public List<Supplier> Search(string keyword = null)
        {
            return QueryList<Supplier>(
                @"SELECT * FROM dbo.Suppliers
                  WHERE IsActive = 1
                    AND (@kw IS NULL OR Name LIKE '%' + @kw + '%' OR Code LIKE '%' + @kw + '%'
                         OR Phone LIKE '%' + @kw + '%' OR TaxCode LIKE '%' + @kw + '%')
                  ORDER BY Name",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public List<Supplier> GetAllIncludingInactive()
        {
            return QueryList<Supplier>("SELECT * FROM dbo.Suppliers ORDER BY Id DESC");
        }

        public Supplier GetById(int id)
        {
            return QuerySingle<Supplier>("SELECT * FROM dbo.Suppliers WHERE Id=@id", P("@id", id));
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            return ToBool(Scalar("SELECT 1 FROM dbo.Suppliers WHERE Code=@c AND Id<>@id",
                P("@c", code), P("@id", excludeId)));
        }

        public int Save(Supplier s)
        {
            if (CodeExists(s.Code, s.Id))
                throw new System.Exception("Mã nhà cung cấp đã tồn tại.");

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Suppliers (Code, Name, ContactPerson, Phone, Email, Address, TaxCode, Note, IsActive)
                    VALUES (@c, @n, @cp, @p, @e, @a, @t, @note, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Suppliers SET Code=@c, Name=@n, ContactPerson=@cp, Phone=@p, Email=@e,
                        Address=@a, TaxCode=@t, Note=@note, IsActive=@act
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", s.Id), P("@c", s.Code), P("@n", s.Name), P("@cp", s.ContactPerson),
                P("@p", s.Phone), P("@e", s.Email), P("@a", s.Address), P("@t", s.TaxCode),
                P("@note", s.Note), P("@act", s.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Suppliers SET IsActive=0 WHERE Id=@id", P("@id", id));
        }
    }
}
