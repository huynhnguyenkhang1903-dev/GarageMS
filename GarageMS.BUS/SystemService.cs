using System;
using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// SystemService - Nghiệp vụ hệ thống: cấu hình, thông tin gara, sao lưu, nhật ký, thông báo.
    /// </summary>
    public class SystemService
    {
        private readonly SystemDal _dal = new SystemDal();

        // ==================== CẤU HÌNH ====================

        public List<SystemConfig> GetConfigs() => _dal.GetAllConfigs();

        public Dictionary<string, string> GetConfigDictionary() => _dal.GetConfigDictionary();

        public string GetConfigValue(string key, string defaultValue = null) => _dal.GetConfigValue(key, defaultValue);

        public OperationResult SaveConfig(string key, string value, string description = null, string dataType = "STRING")
        {
            if (string.IsNullOrWhiteSpace(key)) return OperationResult.Fail("Thiếu tên cấu hình.");
            try
            {
                _dal.SaveConfig(key, value, description, dataType);
                return OperationResult.Ok("Đã lưu cấu hình.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== THÔNG TIN GARA ====================

        public GarageInfo GetGarageInfo() => _dal.GetGarageInfo();

        public OperationResult SaveGarageInfo(GarageInfo g)
        {
            if (string.IsNullOrWhiteSpace(g.Name)) return OperationResult.Fail("Vui lòng nhập tên gara.");
            if (!string.IsNullOrEmpty(g.Email) && !Common.Validation.Validator.IsEmail(g.Email))
                return OperationResult.Fail("Email không hợp lệ.");
            try
            {
                _dal.SaveGarageInfo(g);
                return OperationResult.Ok("Đã lưu thông tin gara.");
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== SAO LƯU ====================

        public OperationResult Backup(string directory, string backupType = "FULL")
        {
            if (string.IsNullOrWhiteSpace(directory) || !DirectoryExists(directory))
                return OperationResult.Fail("Thư mục lưu không tồn tại.");
            try
            {
                if (!System.IO.Directory.Exists(directory))
                    System.IO.Directory.CreateDirectory(directory);
                var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var file = System.IO.Path.Combine(directory, "GarageMS_" + stamp + ".bak");
                _dal.BackupDatabase(file, backupType, SessionContext.CurrentUsername);
                return OperationResult.Ok("Sao lưu thành công: " + file);
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public List<BackupLog> GetBackupLogs() => _dal.GetBackupLogs();

        private static bool DirectoryExists(string path)
        {
            try { return System.IO.Directory.Exists(path); }
            catch { return false; }
        }

        // ==================== NHẬT KÝ ====================

        public List<SystemLog> GetLogs(string module = null, string keyword = null,
                                       DateTime? from = null, DateTime? to = null)
            => _dal.GetSystemLogs(module, keyword, from, to);

        // ==================== THÔNG BÁO ====================

        public List<Notification> GetNotifications(int? userId = null, bool unreadOnly = false)
            => _dal.GetNotifications(userId, unreadOnly);

        public int GetUnreadCount() => _dal.GetUnreadCount(SessionContext.CurrentUserId);

        public OperationResult MarkRead(int id)
        {
            try { _dal.MarkNotificationRead(id); return OperationResult.Ok(); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult MarkAllRead()
        {
            try { _dal.MarkAllNotificationsRead(SessionContext.CurrentUserId); return OperationResult.Ok(); }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== CHUỖI SINH MÃ ====================

        public List<Sequence> GetSequences() => _dal.GetAllSequences();
    }
}
