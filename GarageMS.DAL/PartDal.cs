using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// PartDal - Phụ tùng, danh mục phụ tùng, đơn vị tính.
    /// </summary>
    public class PartDal : BaseRepository
    {
        public List<Part> Search(string keyword = null, bool inStockOnly = false, int? customerId = null)
        {
            var sql = @"SELECT p.*, c.Name AS CategoryName, u.Name AS UnitName,
                               s.Name AS SupplierName,
                               ISNULL(dbo.fn_GetStockOnHand(p.Id, DEFAULT), 0) AS StockOnHand
                        FROM dbo.Parts p
                        LEFT JOIN dbo.PartCategories c ON c.Id = p.CategoryId
                        LEFT JOIN dbo.Units u ON u.Id = p.UnitId
                        LEFT JOIN dbo.Suppliers s ON s.Id = p.SupplierId
                        WHERE p.IsActive = 1
                          AND (@cus IS NULL OR EXISTS (
                              SELECT 1 FROM dbo.RepairOrderParts rop
                              JOIN dbo.RepairOrders ro ON ro.Id = rop.RepairOrderId
                              WHERE rop.PartId = p.Id AND ro.CustomerId = @cus))
                          AND (@kw IS NULL OR p.Name LIKE '%' + @kw + '%'
                               OR p.Code LIKE '%' + @kw + '%' OR p.Barcode LIKE '%' + @kw + '%'
                               OR c.Name LIKE '%' + @kw + '%')
                          AND (@stock = 0 OR dbo.fn_GetStockOnHand(p.Id, DEFAULT) > 0)
                        ORDER BY p.Name";
            return QueryList<Part>(sql,
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword),
                P("@stock", inStockOnly),
                P("@cus", customerId));
        }

        public List<Part> GetAllIncludingInactive(string keyword = null)
        {
            return QueryList<Part>(
                @"SELECT p.*, c.Name AS CategoryName, u.Name AS UnitName, s.Name AS SupplierName
                  FROM dbo.Parts p
                  LEFT JOIN dbo.PartCategories c ON c.Id = p.CategoryId
                  LEFT JOIN dbo.Units u ON u.Id = p.UnitId
                  LEFT JOIN dbo.Suppliers s ON s.Id = p.SupplierId
                  WHERE (@kw IS NULL OR p.Name LIKE '%' + @kw + '%' OR p.Code LIKE '%' + @kw + '%')
                  ORDER BY p.Id DESC",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public Part GetById(int id)
        {
            return QuerySingle<Part>(
                @"SELECT p.*, c.Name AS CategoryName, u.Name AS UnitName, s.Name AS SupplierName,
                         ISNULL(dbo.fn_GetStockOnHand(p.Id, DEFAULT), 0) AS StockOnHand
                  FROM dbo.Parts p
                  LEFT JOIN dbo.PartCategories c ON c.Id = p.CategoryId
                  LEFT JOIN dbo.Units u ON u.Id = p.UnitId
                  LEFT JOIN dbo.Suppliers s ON s.Id = p.SupplierId
                  WHERE p.Id=@id",
                P("@id", id));
        }

        public Part GetByBarcode(string barcode)
        {
            return QuerySingle<Part>(
                "SELECT * FROM dbo.Parts WHERE Barcode=@b AND IsActive=1", P("@b", barcode));
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            return ToBool(Scalar("SELECT 1 FROM dbo.Parts WHERE Code=@c AND Id<>@id",
                P("@c", code), P("@id", excludeId)));
        }

        public bool BarcodeExists(string barcode, int excludeId = 0)
        {
            return ToBool(Scalar("SELECT 1 FROM dbo.Parts WHERE Barcode=@b AND Id<>@id",
                P("@b", barcode), P("@id", excludeId)));
        }

        public int Save(Part p)
        {
            if (CodeExists(p.Code, p.Id))
                throw new System.Exception("Mã phụ tùng đã tồn tại.");
            if (!string.IsNullOrEmpty(p.Barcode) && BarcodeExists(p.Barcode, p.Id))
                throw new System.Exception("Barcode đã tồn tại.");

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Parts (Code, Barcode, Name, CategoryId, UnitId, SupplierId, CostPrice, SalePrice,
                        MinStock, Location, WarrantyMonths, Description, IsActive)
                    VALUES (@c, @b, @n, @cat, @u, @s, @cost, @sale, @min, @loc, @warr, @desc, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Parts SET Code=@c, Barcode=@b, Name=@n, CategoryId=@cat, UnitId=@u, SupplierId=@s,
                        CostPrice=@cost, SalePrice=@sale, MinStock=@min, Location=@loc,
                        WarrantyMonths=@warr, Description=@desc, IsActive=@act, UpdatedAt=GETDATE()
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", p.Id), P("@c", p.Code), P("@b", p.Barcode), P("@n", p.Name), P("@cat", p.CategoryId),
                P("@u", p.UnitId), P("@s", p.SupplierId), P("@cost", p.CostPrice), P("@sale", p.SalePrice),
                P("@min", p.MinStock), P("@loc", p.Location), P("@warr", p.WarrantyMonths),
                P("@desc", p.Description), P("@act", p.IsActive));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Parts SET IsActive=0 WHERE Id=@id", P("@id", id));
        }

        // ==================== DANH MỤC ====================

        public List<PartCategory> GetAllCategories()
        {
            return QueryList<PartCategory>("SELECT * FROM dbo.PartCategories WHERE IsActive=1 ORDER BY Name");
        }

        public List<Unit> GetAllUnits()
        {
            return QueryList<Unit>("SELECT * FROM dbo.Units WHERE IsActive=1 ORDER BY Name");
        }

        // ==================== CẢNH BÁO TỒN KHO ====================

        public List<Part> GetLowStockItems()
        {
            return QueryList<Part>(
                @"SELECT p.*, c.Name AS CategoryName, u.Name AS UnitName,
                         dbo.fn_GetStockOnHand(p.Id, DEFAULT) AS StockOnHand
                  FROM dbo.Parts p
                  LEFT JOIN dbo.PartCategories c ON c.Id = p.CategoryId
                  LEFT JOIN dbo.Units u ON u.Id = p.UnitId
                  WHERE p.IsActive = 1 AND dbo.fn_GetStockOnHand(p.Id, DEFAULT) <= p.MinStock
                  ORDER BY StockOnHand");
        }
    }
}
