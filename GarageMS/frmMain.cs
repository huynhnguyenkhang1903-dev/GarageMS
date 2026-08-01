using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.Data;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmMain - Cửa sổ chính của ứng dụng: Sidebar điều hướng + vùng nội dung.
    /// Menu được lọc theo quyền của người dùng đang đăng nhập.
    /// </summary>
    public partial class frmMain : Form
    {
        private Panel _sidebar;
        private Panel _content;
        private Label _lblUser, _lblRole;
        private Button _btnLogout, _btnChangePassword, _btnTheme;
        private FlowLayoutPanel _navPanel;

        private readonly AuthService _auth = new AuthService();
        private readonly SystemService _system = new SystemService();
        private readonly List<NavItem> _navItems = new List<NavItem>();
        private readonly Dictionary<string, Form> _openForms = new Dictionary<string, Form>();
        private bool _darkMode;

        public frmMain()
        {
            InitializeComponent();
            BuildNav();
            BuildContent();
            BuildSidebar();
            ThemeManager.Apply(this);
            LoadUserInfo();
        }

        private void InitializeComponent()
        {
            Text = "GARA MS - Hệ thống quản lý gara ô tô";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 700);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private class NavItem
        {
            public string Key { get; set; }
            public string Label { get; set; }
            public string Permission { get; set; }
            public Func<Form> Factory { get; set; }
        }

        private void BuildNav()
        {
            AddNav("dashboard", "TỔNG QUAN", "DASHBOARD_VIEW", () => new frmDashboard());
            AddNav("customer", "KHÁCH HÀNG", "CUSTOMER_VIEW", () => new frmCustomer());
            AddNav("vehicle", "PHƯƠNG TIỆN", "VEHICLE_VIEW", () => new frmVehicle());
            AddNav("service", "DỊCH VỤ", "SERVICE_VIEW", () => new frmService());
            AddNav("part", "PHỤ TÙNG", "PART_VIEW", () => new frmPart());
            AddNav("supplier", "NHÀ CUNG CẤP", "SUPPLIER_VIEW", () => new frmSupplier());
            AddNav("warehouse", "KHO & TỒN KHO", "WAREHOUSE_VIEW", () => new frmWarehouse());
            AddNav("repair", "PHIẾU SỬA CHỮA", "REPAIR_VIEW", () => new frmRepairOrder());
            AddNav("invoice", "HÓA ĐƠN & THU TIỀN", "INVOICE_VIEW", () => new frmInvoice());
            AddNav("appointment", "LỊCH HẸN", "APPOINTMENT_VIEW", () => new frmAppointment());
            AddNav("promotion", "KHUYẾN MÃI", "PROMOTION_VIEW", () => new frmPromotion());
            AddNav("employee", "NHÂN SỰ", "EMPLOYEE_VIEW", () => new frmEmployee());
            AddNav("attendance", "CHẤM CÔNG & LƯƠNG", "ATTENDANCE_VIEW", () => new frmAttendance());
            AddNav("report", "BÁO CÁO", "REPORT_VIEW", () => new frmReport());
            AddNav("statistic", "THỐNG KÊ TOP", "STATISTIC_VIEW", () => new frmStatistic());
            AddNav("users", "TÀI KHOẢN", "USER_VIEW", () => new frmUsers());
            AddNav("roles", "VAI TRÒ & QUYỀN", "ROLE_VIEW", () => new frmRoles());
            AddNav("settings", "CẤU HÌNH", "SETTING_VIEW", () => new frmSettings());
            AddNav("log", "NHẬT KÝ HỆ THỐNG", "LOG_VIEW", () => new frmLog());
        }

        private void AddNav(string key, string label, string perm, Func<Form> factory)
        {
            _navItems.Add(new NavItem { Key = key, Label = label, Permission = perm, Factory = factory });
        }

        private void BuildSidebar()
        {
            _sidebar = new Panel { Dock = DockStyle.Left, Width = 240, Tag = "sidebar" };

            var logo = new Panel { Dock = DockStyle.Top, Height = 74, Tag = "sidebar" };
            var logoPic = new PictureBox
            {
                Image = UiResources.Logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(42, 42),
                Location = new Point(16, 16)
            };
            var appName = new Label
            {
                Text = "GARA MS",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(68, 18),
                AutoSize = true
            };
            var appSub = new Label
            {
                Text = "Garage Management",
                Font = new Font("Segoe UI", 8),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(70, 46),
                AutoSize = true
            };
            logo.Controls.AddRange(new Control[] { logoPic, appName, appSub });

            _navPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8),
                Tag = "sidebar",
                BackColor = Color.Transparent
            };

            foreach (var item in _navItems)
            {
                if (!SessionContext.HasPermission(item.Permission)) continue;
                var btn = new Button
                {
                    Text = "  " + item.Label,
                    Name = item.Key,
                    Tag = "nav",
                    TextAlign = ContentAlignment.MiddleLeft,
                    Height = 38,
                    Width = 210,
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(226, 232, 240),
                    BackColor = Color.Transparent,
                    Font = new Font("Segoe UI", 9.5f),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 65, 85);
                btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
                btn.Click += (s, e) => Navigate(btn.Name);
                _navPanel.Controls.Add(btn);
            }

            _sidebar.Controls.Add(_navPanel);
            _sidebar.Controls.Add(logo);

            // Header (user bar)
            var header = new Panel { Dock = DockStyle.Top, Height = 64, Tag = "ribbon" };

            var rightBar = new Panel { Dock = DockStyle.Right, Width = 320, Tag = "ribbon", Padding = new Padding(10, 16, 10, 0) };

            _btnLogout = ThemeManager.CreateButton("Đăng xuất", "danger", 100, 32);
            _btnLogout.Dock = DockStyle.Right;
            _btnLogout.Click += BtnLogout_Click;

            _btnChangePassword = ThemeManager.CreateButton("Đổi mật khẩu", "outline", 110, 32);
            _btnChangePassword.Dock = DockStyle.Right;
            _btnChangePassword.Click += (s, e) => { using (var f = new frmChangePassword()) f.ShowDialog(); };

            _btnTheme = ThemeManager.CreateButton("Chế độ", "outline", 90, 32);
            _btnTheme.Dock = DockStyle.Right;
            _btnTheme.Click += BtnTheme_Click;

            rightBar.Controls.Add(_btnLogout);
            rightBar.Controls.Add(_btnChangePassword);
            rightBar.Controls.Add(_btnTheme);

            _lblUser = new Label
            {
                Text = "Xin chào",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = ThemeManager.Palette.TextColor,
                Location = new Point(20, 12),
                AutoSize = true
            };
            _lblRole = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = ThemeManager.Palette.TextMuted,
                Location = new Point(22, 40),
                AutoSize = true
            };

            header.Controls.Add(rightBar);
            header.Controls.Add(_lblUser);
            header.Controls.Add(_lblRole);

            Controls.Add(header);
            Controls.Add(_sidebar);
        }

        private void BuildContent()
        {
            _content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Tag = "panel"
            };
            Controls.Add(_content);
        }

        private void LoadUserInfo()
        {
            _lblUser.Text = "Xin chào, " + (SessionContext.CurrentFullName ?? SessionContext.CurrentUsername);
            _lblRole.Text = SessionContext.CurrentRoleName ?? "";
        }

        private void Navigate(string key)
        {
            var item = _navItems.Find(n => n.Key == key);
            if (item == null) return;

            _content.Controls.Clear();
            if (item.Factory != null)
            {
                Form form;
                if (!_openForms.ContainsKey(key) || _openForms[key].IsDisposed)
                {
                    form = item.Factory();
                    form.TopLevel = false;
                    form.FormBorderStyle = FormBorderStyle.None;
                    form.Dock = DockStyle.Fill;
                    form.ShowInTaskbar = false;
                    _openForms[key] = form;
                }
                form = _openForms[key];
                _content.Controls.Add(form);
                form.Show();
            }
            else
            {
                var stub = new Panel { Dock = DockStyle.Fill, BackColor = ThemeManager.Palette.PanelBack };
                var lbl = new Label
                {
                    Text = item.Label + "\n\nChức năng này đang được hoàn thiện trong giai đoạn tiếp theo của dự án.",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 13),
                    ForeColor = ThemeManager.Palette.TextMuted,
                    Dock = DockStyle.Fill
                };
                stub.Controls.Add(lbl);
                _content.Controls.Add(stub);
            }
        }

        private void BtnTheme_Click(object sender, EventArgs e)
        {
            _darkMode = !_darkMode;
            ThemeManager.ApplyMode(_darkMode ? ThemeManager.ThemeMode.Dark : ThemeManager.ThemeMode.Light);
            foreach (var f in _openForms.Values)
                if (!f.IsDisposed) ThemeManager.Apply(f);
            ThemeManager.Apply(this);
            LoadUserInfo();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            if (!FormUtil.Confirm("Bạn có chắc chắn muốn đăng xuất?", "Đăng xuất")) return;
            _auth.Logout();
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            foreach (var f in _openForms.Values)
                if (!f.IsDisposed) f.Dispose();
        }
    }
}
