using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace GarageMS.Common.UI
{
    /// <summary>
    /// FormUtil - Tiện ích dùng chung cho giao diện:
    /// hộp thoại thông báo, xác nhận, hỏi, tạo tooltip, định dạng tiền tệ...
    /// </summary>
    public static class FormUtil
    {
        public static void ShowInfo(string message, string title = "Thông báo")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowSuccess(string message, string title = "Thành công")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowWarning(string message, string title = "Cảnh báo")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void ShowError(string message, string title = "Lỗi")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool Confirm(string message, string title = "Xác nhận")
        {
            return MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        public static string FormatVnd(decimal value)
        {
            return value.ToString("N0") + " đ";
        }

        public static string FormatVnd(decimal? value)
        {
            return value.HasValue ? FormatVnd(value.Value) : "0 đ";
        }

        public static string FormatNumber(decimal value)
        {
            return value.ToString("N0");
        }

        public static string FormatDate(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd/MM/yyyy HH:mm") : "";
        }

        public static string FormatDateOnly(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd/MM/yyyy") : "";
        }

        public static string GetIpAddress()
        {
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        return ip.ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }

        /// <summary>
        /// Thiết lập cột DataGridView theo mô tả.
        /// </summary>
        public static void SetupGrid(DataGridView grid, params string[] columns)
        {
            grid.Columns.Clear();
            foreach (var col in columns)
            {
                var parts = col.Split('|');
                var name = parts[0];
                var header = parts.Length > 1 ? parts[1] : name;
                var width = parts.Length > 2 ? Convert.ToInt32(parts[2]) : 100;
                var hidden = parts.Length > 3 && parts[3] == "H";
                var format = parts.Length > 4 ? parts[4] : "";

                var c = new DataGridViewTextBoxColumn
                {
                    Name = name,
                    HeaderText = header,
                    Width = width,
                    Visible = !hidden,
                    ReadOnly = true
                };
                if (format == "M")
                    c.DefaultCellStyle.Format = "#,##0";
                else if (format == "D")
                    c.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                else if (format == "S")
                    c.DefaultCellStyle.Format = "dd/MM/yyyy";
                else if (format == "N2")
                    c.DefaultCellStyle.Format = "N2";
                grid.Columns.Add(c);
            }
            grid.AutoGenerateColumns = false;
        }

        /// <summary>
        /// Gắn DataSource và ánh xạ cột DataGridView từ DataTable.
        /// </summary>
        public static void BindGrid(DataGridView grid, System.Data.DataTable table)
        {
            grid.DataSource = table;
        }

        /// <summary>
        /// Sinh mã tiếp theo theo prefix (VD: prefix="SV", codes=["SV001","SV002"] -> "SV003").
        /// </summary>
        public static string NextCode(string prefix, System.Collections.Generic.IList<string> codes, int digits)
        {
            long max = 0;
            if (codes != null)
            {
                foreach (var c in codes)
                {
                    if (string.IsNullOrEmpty(c) || !c.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) continue;
                    var num = c.Substring(prefix.Length);
                    if (long.TryParse(num, out var v) && v > max) max = v;
                }
            }
            return prefix + (max + 1).ToString("D" + digits);
        }

        /// <summary>
        /// Đặt text vào một Control an toàn khi cần cập nhật từ luồng khác.
        /// </summary>
        public static void SafeInvoke(Control ctrl, Action action)
        {
            if (ctrl.InvokeRequired) ctrl.BeginInvoke(action);
            else action();
        }

        /// <summary>
        /// Xây dựng nút menu sidebar.
        /// </summary>
        public static Button CreateMenuButton(string text, int height = 44)
        {
            var btn = new Button
            {
                Text = "    " + text,
                Dock = DockStyle.Top,
                Height = height,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Tag = "menu",
                Font = new Font("Segoe UI", 10.5f)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        /// <summary>
        /// Tạo ToolTip dùng chung.
        /// </summary>
        public static ToolTip CreateToolTip()
        {
            return new ToolTip { InitialDelay = 300, AutoPopDelay = 5000, IsBalloon = false };
        }
    }
}
