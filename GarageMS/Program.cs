using System;
using System.Threading;
using System.Windows.Forms;
using GarageMS.Common.Configuration;
using GarageMS.Common.Data;

namespace GarageMS
{
    internal static class Program
    {
        /// <summary>The main entry point for the application.</summary>
        [STAThread]
        static void Main()
        {
            // Xử lý ngoại lệ toàn cục
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Nạp cấu hình kết nối
            var conn = AppConfig.GetConnectionString();
            if (string.IsNullOrWhiteSpace(conn))
            {
                MessageBox.Show(
                    "Chưa cấu hình kết nối cơ sở dữ liệu.\n" +
                    "Hãy mở màn hình Cấu hình hệ thống để nhập Server/DB.",
                    "GARA MS - Lỗi cấu hình", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Application.Exit();
                return;
            }
            DbHelper.ConnectionString = conn;

            // Màn hình đăng nhập
            using (var login = new frmLogin())
            {
                var result = login.ShowDialog();
                if (result != DialogResult.OK || !SessionContext.IsLoggedIn)
                {
                    Application.Exit();
                    return;
                }
            }

            // Màn hình chính
            Application.Run(new frmMain());
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            HandleError("Lỗi giao diện", e.Exception);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            if (ex != null) HandleError("Lỗi không lường trước", ex);
        }

        private static void HandleError(string title, Exception ex)
        {
            try { GarageMS.Common.Logging.FileLogger.Error(ex.Message, ex); } catch { }
            MessageBox.Show("Đã xảy ra lỗi: " + ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
