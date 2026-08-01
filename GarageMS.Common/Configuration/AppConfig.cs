using System;
using System.Configuration;
using System.IO;

namespace GarageMS.Common.Configuration
{
    /// <summary>
    /// AppConfig - Đọc cấu hình từ App.config (connection string, appSettings).
    /// Hỗ trợ file cấu hình ngoài (Config/connection.config) khi cần.
    /// </summary>
    public static class AppConfig
    {
        private const string DefaultConnectionName = "GarageMS";

        /// <summary>
        /// Đường dẫn file cấu hình ngoài (nếu tồn tại sẽ ưu tiên hơn App.config).
        /// </summary>
        private static readonly string ExternalConfigPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "connection.config");

        /// <summary>
        /// Lấy connection string. Ưu tiên file ngoài, sau đó App.config.
        /// </summary>
        public static string GetConnectionString()
        {
            try
            {
                if (File.Exists(ExternalConfigPath))
                {
                    var content = File.ReadAllText(ExternalConfigPath);
                    var match = System.Text.RegularExpressions.Regex.Match(content,
                        @"(?is)connectionString\s*=\s*""([^""]+)""");
                    if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
                        return match.Groups[1].Value;
                }
            }
            catch { /* rơi xuống cấu hình mặc định */ }

            var cs = ConfigurationManager.ConnectionStrings[DefaultConnectionName];
            return cs != null ? cs.ConnectionString : null;
        }

        /// <summary>
        /// Lưu connection string ra file cấu hình ngoài.
        /// </summary>
        public static void SaveConnectionString(string connectionString)
        {
            var dir = Path.GetDirectoryName(ExternalConfigPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var xml = string.Format(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<connectionStrings>\r\n  <add name=\"GarageMS\" connectionString=\"{0}\" providerName=\"System.Data.SqlClient\" />\r\n</connectionStrings>\r\n",
                connectionString.Replace("\"", "&quot;"));
            File.WriteAllText(ExternalConfigPath, xml);
        }

        /// <summary>
        /// Đọc giá trị appSettings từ App.config hoặc file ngoài.
        /// </summary>
        public static string GetSetting(string key, string defaultValue = null)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }
    }
}
