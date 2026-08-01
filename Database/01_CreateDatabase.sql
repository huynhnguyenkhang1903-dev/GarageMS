/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 01_CreateDatabase.sql
   MỤC ĐÍCH: Tạo cơ sở dữ liệu GarageMS với collation tiếng Việt.
   CÁCH DÙNG: Chạy trên SQL Server (hoặc SQL Server LocalDB).
   ============================================================= */

IF DB_ID(N'GarageMS') IS NOT NULL
BEGIN
    PRINT N'Database [GarageMS] đã tồn tại.';
END
ELSE
BEGIN
    CREATE DATABASE [GarageMS]
    COLLATE Vietnamese_CI_AS;
    PRINT N'Database [GarageMS] đã được tạo.';
END
GO

ALTER DATABASE [GarageMS] SET RECOVERY SIMPLE;
GO

USE [GarageMS];
GO

PRINT N'=== Sẵn sàng tạo schema cho database GarageMS ===';
GO
