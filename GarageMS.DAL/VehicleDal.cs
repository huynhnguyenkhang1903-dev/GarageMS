using System.Collections.Generic;
using System.Linq;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// VehicleDal - Truy xuất dữ liệu xe và danh mục hãng/dòng xe.
    /// </summary>
    public class VehicleDal : BaseRepository
    {
        public List<Vehicle> Search(string keyword = null, int? customerId = null)
        {
            return QueryList<Vehicle>(
                @"SELECT * FROM dbo.vw_Vehicles
                  WHERE IsActive = 1
                    AND (@cus IS NULL OR CustomerId = @cus)
                    AND (@kw IS NULL OR PlateNumber LIKE '%' + @kw + '%'
                         OR VIN LIKE '%' + @kw + '%' OR EngineNumber LIKE '%' + @kw + '%'
                         OR CustomerName LIKE '%' + @kw + '%' OR ModelName LIKE '%' + @kw + '%')
                  ORDER BY Id DESC",
                P("@cus", customerId), P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public Vehicle GetById(int id)
        {
            return QuerySingle<Vehicle>("SELECT * FROM dbo.vw_Vehicles WHERE Id=@id", P("@id", id));
        }

        public List<Vehicle> GetByCustomer(int customerId)
        {
            return QueryList<Vehicle>(
                "SELECT * FROM dbo.vw_Vehicles WHERE CustomerId=@cus AND IsActive=1 ORDER BY Id DESC",
                P("@cus", customerId));
        }

        /// <summary>
        /// Kiểm tra biển số/VIN/Số khung trùng lặp.
        /// </summary>
        public bool CheckDuplicate(string plate, string vin, string engine, int excludeId = 0)
        {
            return ToBool(Scalar(
                @"SELECT 1 FROM dbo.Vehicles
                  WHERE Id <> @id AND (PlateNumber = @p OR (@v IS NOT NULL AND VIN = @v) OR (@e IS NOT NULL AND EngineNumber = @e))",
                P("@id", excludeId), P("@p", plate), P("@v", vin), P("@e", engine)));
        }

        public int Save(Vehicle v)
        {
            if (CheckDuplicate(v.PlateNumber, v.VIN, v.EngineNumber, v.Id))
                throw new System.Exception("Biển số / VIN / Số máy đã tồn tại trong hệ thống.");

            var dt = Query(
                @"IF @id = 0
                  BEGIN
                    INSERT INTO dbo.Vehicles (PlateNumber, VIN, EngineNumber, ChassisNumber, ModelId, Color,
                        YearManufacture, Mileage, CustomerId, FuelType, Gearbox, Note, IsActive, CreatedBy)
                    VALUES (@p, @v, @e, @cs, @m, @color, @yr, @mile, @cus, @fuel, @gear, @note, 1, @by);
                    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
                  END
                  ELSE
                  BEGIN
                    UPDATE dbo.Vehicles SET PlateNumber=@p, VIN=@v, EngineNumber=@e, ChassisNumber=@cs,
                        ModelId=@m, Color=@color, YearManufacture=@yr, Mileage=@mile,
                        CustomerId=@cus, FuelType=@fuel, Gearbox=@gear, Note=@note, UpdatedAt=GETDATE()
                    WHERE Id=@id;
                    SELECT @id AS Id;
                  END",
                P("@id", v.Id), P("@p", v.PlateNumber), P("@v", v.VIN), P("@e", v.EngineNumber),
                P("@cs", v.ChassisNumber), P("@m", v.ModelId), P("@color", v.Color),
                P("@yr", v.YearManufacture), P("@mile", v.Mileage), P("@cus", v.CustomerId),
                P("@fuel", v.FuelType), P("@gear", v.Gearbox), P("@note", v.Note), P("@by", v.CreatedBy));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0]["Id"] : 0;
        }

        public void Delete(int id)
        {
            Execute("UPDATE dbo.Vehicles SET IsActive=0 WHERE Id=@id", P("@id", id));
        }

        // ==================== HÃNG / DÒNG XE ====================

        public List<VehicleBrand> GetAllBrands()
        {
            return QueryList<VehicleBrand>("SELECT * FROM dbo.VehicleBrands WHERE IsActive=1 ORDER BY Name");
        }

        public List<VehicleModel> GetModelsByBrand(int brandId)
        {
            return QueryList<VehicleModel>(
                @"SELECT m.*, b.Name AS BrandName FROM dbo.VehicleModels m
                  JOIN dbo.VehicleBrands b ON b.Id=m.BrandId
                  WHERE m.BrandId=@bid AND m.IsActive=1 ORDER BY m.Name",
                P("@bid", brandId));
        }

        public List<VehicleModel> GetAllModels()
        {
            return QueryList<VehicleModel>(
                @"SELECT m.*, b.Name AS BrandName FROM dbo.VehicleModels m
                  JOIN dbo.VehicleBrands b ON b.Id=m.BrandId
                  WHERE m.IsActive=1 ORDER BY b.Name, m.Name");
        }

        // ==================== LỊCH SỬ SỬA CHỮA XE ====================

        public List<RepairOrder> GetVehicleServiceHistory(int vehicleId)
        {
            return QueryList<RepairOrder>(
                @"SELECT * FROM dbo.vw_VehicleServiceHistory WHERE VehicleId=@id ORDER BY ReceivedDate DESC",
                P("@id", vehicleId));
        }
    }
}
