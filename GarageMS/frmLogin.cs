using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmLogin - Màn hình đăng nhập hệ thống GARA MS.
    /// </summary>
    public partial class frmLogin : Form
    {
        private readonly AuthService _auth = new AuthService();

        private Panel _leftPanel;
        private Panel _rightPanel;
        private TextBox _txtUsername;
        private TextBox _txtPassword;
        private CheckBox _chkRemember;
        private Label _lblStatus;

        public frmLogin()
        {
            InitializeComponent();
            SetupUi();
            ApplyTheme();
            FormUtil.SafeInvoke(this, () => _txtUsername.Focus());
        }

        private void InitializeComponent()
        {
            this.Text = "Đăng nhập - GARA MS";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.ClientSize = new Size(980, 600);
            this.Font = new Font("Segoe UI", 10);
            this.Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            // ===== Left panel (thương hiệu) =====
            _leftPanel = new Panel { Dock = DockStyle.Left, Width = 430, Tag = "sidebar" };
            var leftTitle = new Label
            {
                Text = "GARA MS",
                Font = new Font("Segoe UI", 30, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                BackColor = Color.Transparent
            };
            var leftSub = new Label
            {
                Text = "HỆ THỐNG QUẢN LÝ GARA Ô TÔ CHUYÊN NGHIỆP",
                Font = new Font("Segoe UI", 12),
                ForeColor = Color.FromArgb(200, 215, 255),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            var leftTag = new Label
            {
                Text = "Tiếp nhận • Sửa chữa • Kho • Hóa đơn • Báo cáo",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(160, 180, 240),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            var logo = new PictureBox
            {
                Image = UiResources.Logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(120, 120),
                BackColor = Color.Transparent
            };
            _leftPanel.Controls.Add(logo);
            _leftPanel.Controls.Add(leftTitle);
            _leftPanel.Controls.Add(leftSub);
            _leftPanel.Controls.Add(leftTag);
            logo.Location = new Point(160, 120);
            leftTitle.Location = new Point(150, 260);
            leftSub.Location = new Point(60, 320);
            leftTag.Location = new Point(95, 350);

            // ===== Right panel (form đăng nhập) =====
            _rightPanel = new Panel { Dock = DockStyle.Fill, Tag = "card" };

            var title = new Label
            {
                Text = "ĐĂNG NHẬP",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                AutoSize = true
            };
            var sub = new Label
            {
                Text = "Nhập thông tin tài khoản để tiếp tục",
                Font = new Font("Segoe UI", 10),
                ForeColor = p.TextMuted,
                AutoSize = true
            };

            _txtUsername = new GTextBox { Font = new Font("Segoe UI", 12), PlaceholderText = "Tên đăng nhập hoặc Email" };
            _txtPassword = new GTextBox { Font = new Font("Segoe UI", 12), UseSystemPasswordChar = true, PlaceholderText = "Mật khẩu" };

            _chkRemember = new CheckBox { Text = "Ghi nhớ đăng nhập", AutoSize = true };

            var btnLogin = ThemeManager.CreateButton("ĐĂNG NHẬP", "primary", 320, 44);
            btnLogin.Click += BtnLogin_Click;

            var lblForgot = new LinkLabel { Text = "Quên mật khẩu?", AutoSize = true, LinkColor = p.Accent, ActiveLinkColor = p.Accent };
            lblForgot.LinkClicked += (s, e) => { Hide(); new frmForgotPassword().ShowDialog(); Show(); };

            var lblRegister = new LinkLabel { Text = "Chưa có tài khoản? Đăng ký", AutoSize = true, LinkColor = p.Accent, ActiveLinkColor = p.Accent };
            lblRegister.LinkClicked += (s, e) => { Hide(); new frmRegister().ShowDialog(); Show(); };

            _lblStatus = new Label { Font = new Font("Segoe UI", 9), AutoSize = true, ForeColor = p.Danger };

            // Layout thủ công trên panel phải
            title.Location = new Point(90, 90);
            sub.Location = new Point(90, 130);
            _txtUsername.Location = new Point(90, 175);
            _txtUsername.Width = 320;
            _txtPassword.Location = new Point(90, 230);
            _txtPassword.Width = 320;
            _chkRemember.Location = new Point(90, 285);
            btnLogin.Location = new Point(90, 325);
            _lblStatus.Location = new Point(90, 385);
            lblForgot.Location = new Point(90, 440);
            lblRegister.Location = new Point(90, 470);

            _rightPanel.Controls.AddRange(new Control[]
            {
                title, sub, _txtUsername, _txtPassword, _chkRemember, btnLogin, _lblStatus, lblForgot, lblRegister
            });

            // ===== Tổng hợp =====
            Controls.Add(_rightPanel);
            Controls.Add(_leftPanel);

            _txtPassword.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnLogin_Click(s, e); };
            _txtUsername.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) _txtPassword.Focus(); };
            AcceptButton = new Button(); // tránh Enter mặc định
        }

        private void ApplyTheme()
        {
            ThemeManager.Apply(this);
            // Tô màu gradient nền trái
            _leftPanel.Paint += (s, e) =>
            {
                var rect = _leftPanel.ClientRectangle;
                if (rect.Width <= 0 || rect.Height <= 0) return;
                using (var grad = new LinearGradientBrush(rect, ThemeManager.Palette.PrimaryDark, ThemeManager.Palette.Primary, 45f))
                    e.Graphics.FillRectangle(grad, rect);
            };
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            var username = _txtUsername.Text.Trim();
            var password = _txtPassword.Text;

            _lblStatus.Text = "";
            Cursor = Cursors.WaitCursor;
            try
            {
                var result = _auth.Login(username, password, Environment.MachineName);
                if (result.Success)
                {
                    if (_chkRemember.Checked) SaveRemember(username);
                    else ClearRemember();
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    _lblStatus.Text = result.Message;
                    _txtPassword.SelectAll();
                    _txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Lỗi kết nối cơ sở dữ liệu: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private static void SaveRemember(string username)
        {
            try
            {
                var path = System.IO.Path.Combine(Application.StartupPath, "Config", "remember.txt");
                var dir = System.IO.Path.GetDirectoryName(path);
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(path, username);
            }
            catch { }
        }

        private void ClearRemember()
        {
            try
            {
                var path = System.IO.Path.Combine(Application.StartupPath, "Config", "remember.txt");
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch { }
        }
    }
}
