using System;
using System.IO;
using System.Text;

namespace GarageMS.Common.Logging
{
    /// <summary>
    /// FileLogger - Ghi log lỗi/hoạt động ra file trên đĩa.
    /// Đường dẫn: <BaseDir>\Logs\yyyy-MM-dd.log
    /// </summary>
    public static class FileLogger
    {
        private static readonly object _lock = new object();

        public static string LogDirectory
        {
            get
            {
                var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        /// <summary>
        /// Ghi log lỗi (kèm stack trace).
        /// </summary>
        public static void Error(string message, Exception ex = null)
        {
            Write("ERROR", message + (ex != null ? Environment.NewLine + ex.ToString() : string.Empty));
        }

        /// <summary>
        /// Ghi log thông tin.
        /// </summary>
        public static void Info(string message)
        {
            Write("INFO", message);
        }

        /// <summary>
        /// Ghi log cảnh báo.
        /// </summary>
        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (_lock)
                {
                    var file = Path.Combine(LogDirectory, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                    var sb = new StringBuilder();
                    sb.AppendFormat("[{0:yyyy-MM-dd HH:mm:ss.fff}] [{1}] {2}{3}",
                        DateTime.Now, level, message, Environment.NewLine);
                    File.AppendAllText(file, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Không để lỗi log làm sập ứng dụng
            }
        }
    }
}
