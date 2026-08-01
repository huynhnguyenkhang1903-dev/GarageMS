/* =============================================================
   GARAGE MS - HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP
   -------------------------------------------------------------
   FILE    : 08_Backup.sql
   MỤC ĐÍCH: Sao lưu / phục hồi cơ sở dữ liệu (backup & restore).
   LƯU Ý   : Thay đổi đường dẫn @BackupPath cho phù hợp môi trường.
   ============================================================= */

USE [GarageMS];
GO

-- Cách 1: Sao lưu trực tiếp bằng câu lệnh BACKUP
BACKUP DATABASE [GarageMS]
TO DISK = N'D:\Backups\GarageMS\GarageMS_Full_20260801.bak'
WITH FORMAT, INIT,
     NAME = N'GarageMS-Full Database Backup',
     STATS = 10;
GO

-- Cách 2: Sao lưu qua stored procedure (ghi nhật ký backup)
DECLARE @path NVARCHAR(500) = N'D:\Backups\GarageMS\GarageMS_Manual_' + REPLACE(CONVERT(NVARCHAR(20), GETDATE(), 120), ':', '') + N'.bak';
EXEC dbo.sp_BackupDatabase @FilePath = @path, @BackupType = N'FULL', @CreatedBy = N'admin';
PRINT N'Backup hoàn tất tại: ' + @path;
GO

/* =============================================================
   PHỤC HỒI DATABASE (RESTORE)
   - Phải chạy trong master (không phải GarageMS)
   - Ví dụ khi cần phục hồi từ file .bak
   ============================================================= */
/*
USE [master];
GO
IF DB_ID(N'GarageMS') IS NOT NULL
BEGIN
    ALTER DATABASE [GarageMS] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END
GO
RESTORE DATABASE [GarageMS]
FROM DISK = N'D:\Backups\GarageMS\GarageMS_Full_20260801.bak'
WITH REPLACE, RECOVERY;
GO
*/

/* =============================================================
   LỊCH SAO LƯU ĐỀ XUẤT (dùng SQL Agent cho bản production)
   -------------------------------------------------------------
   -- Full backup mỗi tối lúc 23:00
   EXEC msdb.dbo.sp_add_job ...
   -- Hoặc tạo Maintenance Plan trong SSMS.
   ============================================================= */
GO
PRINT N'Script backup đã sẵn sàng.';
GO
