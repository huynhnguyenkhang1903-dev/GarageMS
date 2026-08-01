using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmRegister - Đăng ký tài khoản khách hàng.
    /// </summary>
    public partial class frmRegister : Form
    {
        private readonly AuthService _auth = new AuthService();

        private TextBox _txtUsername, _txtFullName, _txtEmail, _txtPhone, _txtPassword, _txtConfirm;

        public frmRegister()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Đăng ký tài khoản - GARA MS";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(440, 560);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            var title = ThemeManager.CreateTitle("ĐĂNG KÝ TÀI KHOẢN", 18);
            title.Location = new Point(40, 30);

            _txtUsername = MakeInput(40, 90, "Tên đăng nhập (ít nhất 4 ký tự)");
            _txtFullName = MakeInput(40, 145, "Họ và tên");
            _txtEmail = MakeInput(40, 200, "Email");
            _txtPhone = MakeInput(40, 255, "Số điện thoại");
            _txtPassword = MakeInput(40, 310, "Mật khẩu (tối thiểu 8 ký tự)");
            _txtConfirm = MakeInput(40, 365, "Nhập lại mật khẩu");
            _txtPassword.UseSystemPasswordChar = true;
            _txtConfirm.UseSystemPasswordChar = true;

            var btnRegister = ThemeManager.CreateButton("ĐĂNG KÝ", "primary", 360, 42);
            btnRegister.Location = new Point(40, 430);
            btnRegister.Click += BtnRegister_Click;

            var lblBack = new LinkLabel { Text = "← Quay lại đăng nhập", AutoSize = true, LinkColor = p.Accent };
            lblBack.Location = new Point(40, 495);
            lblBack.LinkClicked += (s, e) => Close();

            Controls.AddRange(new Control[] { title, _txtUsername, _txtFullName, _txtEmail, _txtPhone, _txtPassword, _txtConfirm, btnRegister, lblBack });
        }

        private TextBox MakeInput(int x, int y, string placeholder)
        {
            var tb = new GTextBox
            {
                Location = new Point(x, y),
                Width = 360,
                Font = new Font("Segoe UI", 11),
                PlaceholderText = placeholder
            };
            return tb;
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var result = _auth.Register(_txtUsername.Text, _txtPassword.Text, _txtConfirm.Text,
                    _txtFullName.Text, _txtEmail.Text, _txtPhone.Text);
                if (result.Success)
                {
                    FormUtil.ShowSuccess("Đăng ký thành công! Bạn có thể đăng nhập ngay bây giờ.");
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    FormUtil.ShowWarning(result.Message);
                }
            }
            catch (Exception ex)
            {
                FormUtil.ShowError(ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
