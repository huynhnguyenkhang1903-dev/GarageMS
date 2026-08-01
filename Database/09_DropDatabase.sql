/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 09_DropDatabase.sql
   MỤC ĐÍCH: Xóa toàn bộ database (dùng khi muốn cài lại sạch).
   CẢNH BÁO: Lệnh này xóa toàn bộ dữ liệu!
   ============================================================= */

USE [master];
GO

IF DB_ID(N'GarageMS') IS NOT NULL
BEGIN
    ALTER DATABASE [GarageMS] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [GarageMS];
    PRINT N'Database [GarageMS] đã bị xóa.';
END
GO
