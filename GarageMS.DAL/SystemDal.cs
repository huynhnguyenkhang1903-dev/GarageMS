using System.Collections.Generic;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// SystemDal - Cấu hình hệ thống, thông tin gara, sao lưu, nhật ký, thông báo, chuỗi sinh mã.
    /// </summary>
    public class SystemDal : BaseRepository
    {
        // ==================== CẤU HÌNH ====================

        public List<SystemConfig> GetAllConfigs()
        {
            return QueryList<SystemConfig>("SELECT ConfigKey, ConfigValue, Description, DataType FROM dbo.SystemConfigs ORDER BY ConfigKey");
        }

        public SystemConfig GetConfig(string key)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_GetConfig", P("@ConfigKey", key));
            return dt.Rows.Count > 0 ? MapRow<SystemConfig>(dt.Rows[0]) : null;
        }

        public string GetConfigValue(string key, string defaultValue = null)
        {
            var cfg = GetConfig(key);
            return cfg == null ? defaultValue : cfg.ConfigValue;
        }

        public void SaveConfig(string key, string value, string description = null, string dataType = "STRING")
        {
            DbHelper.ExecuteProcNonQuery("sp_SaveConfig",
                P("@ConfigKey", key), P("@ConfigValue", value),
                P("@Description", description), P("@DataType", dataType));
        }

        public Dictionary<string, string> GetConfigDictionary()
        {
            var list = GetAllConfigs();
            return list.ToDictionary(x => x.ConfigKey, x => x.ConfigValue);
        }

        // ==================== THÔNG TIN GARA ====================

        public GarageInfo GetGarageInfo()
        {
            return QuerySingle<GarageInfo>(
                @"SELECT TOP 1 Name, Address, Phone, Hotline, Email, TaxCode, Website, Slogan,
                         LogoPath, BankAccount, BankName, BankBranch, InvoiceFooter, RegistrationNo, UpdatedAt
                  FROM dbo.GarageInfo WHERE Id = (SELECT MAX(Id) FROM dbo.GarageInfo)");
        }

        public void SaveGarageInfo(GarageInfo g)
        {
            var dt = Query(
                @"IF EXISTS (SELECT 1 FROM dbo.GarageInfo)
                  BEGIN
                    UPDATE dbo.GarageInfo SET Name=@name, Address=@addr, Phone=@phone, Hotline=@hotline,
                        Email=@email, TaxCode=@tax, Website=@web, Slogan=@slogan, LogoPath=@logo,
                        BankAccount=@ba, BankName=@bn, BankBranch=@bb, InvoiceFooter=@foot, RegistrationNo=@reg,
                        UpdatedAt=GETDATE();
                  END
                  ELSE
                  BEGIN
                    INSERT INTO dbo.GarageInfo (Name, Address, Phone, Hotline, Email, TaxCode, Website, Slogan,
                        LogoPath, BankAccount, BankName, BankBranch, InvoiceFooter, RegistrationNo, UpdatedAt)
                    VALUES (@name, @addr, @phone, @hotline, @email, @tax, @web, @slogan, @logo,
                        @ba, @bn, @bb, @foot, @reg, GETDATE());
                  END",
                P("@name", g.Name), P("@addr", g.Address), P("@phone", g.Phone), P("@hotline", g.Hotline),
                P("@email", g.Email), P("@tax", g.TaxCode), P("@web", g.Website), P("@slogan", g.Slogan),
                P("@logo", g.LogoPath), P("@ba", g.BankAccount), P("@bn", g.BankName), P("@bb", g.BankBranch),
                P("@foot", g.InvoiceFooter), P("@reg", g.RegistrationNo));
        }

        // ==================== SAO LƯU ====================

        public void BackupDatabase(string filePath, string backupType = "FULL", string createdBy = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_BackupDatabase",
                P("@FilePath", filePath), P("@BackupType", backupType), P("@CreatedBy", createdBy));
        }

        public List<BackupLog> GetBackupLogs()
        {
            return QueryList<BackupLog>("SELECT * FROM dbo.BackupLogs ORDER BY StartedAt DESC");
        }

        // ==================== NHẬT KÝ HỆ THỐNG ====================

        public List<SystemLog> GetSystemLogs(string module = null, string keyword = null,
                                             System.DateTime? from = null, System.DateTime? to = null)
        {
            return QueryList<SystemLog>(
                @"SELECT * FROM dbo.SystemLogs
                  WHERE (@mod IS NULL OR Module = @mod)
                    AND (@kw IS NULL OR Username LIKE '%' + @kw + '%' OR Action LIKE '%' + @kw + '%'
                         OR RecordId LIKE '%' + @kw + '%')
                    AND (@from IS NULL OR CreatedAt >= @from)
                    AND (@to IS NULL OR CreatedAt < DATEADD(DAY, 1, @to))
                  ORDER BY Id DESC",
                P("@mod", module), P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword),
                P("@from", from), P("@to", to));
        }

        // ==================== THÔNG BÁO ====================

        public List<Notification> GetNotifications(int? userId = null, bool unreadOnly = false)
        {
            return QueryList<Notification>(
                @"SELECT * FROM dbo.vw_Notifications
                  WHERE (@uid IS NULL OR UserId = @uid OR UserId IS NULL)
                    AND (@unread = 0 OR IsRead = 0)
                  ORDER BY Id DESC",
                P("@uid", userId), P("@unread", unreadOnly));
        }

        public int GetUnreadCount(int? userId = null)
        {
            return ToInt(Scalar(
                @"SELECT COUNT(*) FROM dbo.Notifications
                  WHERE IsRead = 0 AND (@uid IS NULL OR UserId = @uid OR UserId IS NULL)",
                P("@uid", userId))) ?? 0;
        }

        public void MarkNotificationRead(int notificationId)
        {
            DbHelper.ExecuteProcNonQuery("sp_MarkNotificationRead", P("@NotificationId", notificationId));
        }

        public void MarkAllNotificationsRead(int? userId = null)
        {
            Execute(
                @"UPDATE dbo.Notifications SET IsRead=1, ReadAt=GETDATE()
                  WHERE IsRead=0 AND (@uid IS NULL OR UserId=@uid OR UserId IS NULL)",
                P("@uid", userId));
        }

        public void CreateNotification(int? userId, string title, string content,
                                       string type = "INFO", string linkTo = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_CreateNotification",
                P("@UserId", userId), P("@Title", title), P("@Content", content),
                P("@NotificationType", type), P("@LinkTo", linkTo));
        }

        // ==================== CHUỖI SINH MÃ ====================

        public List<Sequence> GetAllSequences()
        {
            return QueryList<Sequence>("SELECT * FROM dbo.Sequences ORDER BY SeqName");
        }
    }
}
