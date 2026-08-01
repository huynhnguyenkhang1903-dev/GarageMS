using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmForgotPassword - Quên mật khẩu: nhập email → nhận OTP → đặt mật khẩu mới.
    /// </summary>
    public partial class frmForgotPassword : Form
    {
        private readonly AuthService _auth = new AuthService();

        private TextBox _txtEmail, _txtOtp, _txtPassword, _txtConfirm;
        private Button _btnSendOtp, _btnSubmit;
        private Label _lblStatus;

        private int _step; // 1 = nhập email, 2 = nhập OTP + mật khẩu

        public frmForgotPassword()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            _step = 1;
        }

        private void InitializeComponent()
        {
            Text = "Quên mật khẩu - GARA MS";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(440, 420);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            var title = ThemeManager.CreateTitle("KHÔI PHỤC MẬT KHẨU", 18);
            title.Location = new Point(40, 30);

            _txtEmail = MakeInput(40, 90, "Email đăng ký tài khoản");
            _btnSendOtp = ThemeManager.CreateButton("GỬI MÃ OTP", "primary", 160, 38);
            _btnSendOtp.Location = new Point(240, 88);
            _btnSendOtp.Click += BtnSendOtp_Click;

            _txtOtp = MakeInput(40, 150, "Nhập mã OTP (6 số)");
            _txtPassword = MakeInput(40, 205, "Mật khẩu mới");
            _txtConfirm = MakeInput(40, 260, "Nhập lại mật khẩu mới");
            _txtPassword.UseSystemPasswordChar = true;
            _txtConfirm.UseSystemPasswordChar = true;

            _btnSubmit = ThemeManager.CreateButton("ĐẶT LẠI MẬT KHẨU", "success", 360, 42);
            _btnSubmit.Location = new Point(40, 320);
            _btnSubmit.Click += BtnSubmit_Click;

            _lblStatus = new Label { AutoSize = true, Font = new Font("Segoe UI", 9), ForeColor = p.Danger };
            _lblStatus.Location = new Point(40, 375);

            Controls.AddRange(new Control[] { title, _txtEmail, _btnSendOtp, _txtOtp, _txtPassword, _txtConfirm, _btnSubmit, _lblStatus });
        }

        private TextBox MakeInput(int x, int y, string placeholder)
        {
            return new GTextBox
            {
                Location = new Point(x, y),
                Width = 360,
                Font = new Font("Segoe UI", 11),
                PlaceholderText = placeholder
            };
        }

        private void BtnSendOtp_Click(object sender, EventArgs e)
        {
            _lblStatus.Text = "";
            Cursor = Cursors.WaitCursor;
            try
            {
                var result = _auth.SendResetOtp(_txtEmail.Text);
                if (result.Success)
                {
                    _lblStatus.ForeColor = ThemeManager.Palette.Success;
                    _lblStatus.Text = result.Message;
                    _txtOtp.Enabled = true;
                    _step = 2;
                }
                else
                {
                    _lblStatus.ForeColor = ThemeManager.Palette.Danger;
                    _lblStatus.Text = result.Message;
                }
            }
            catch (Exception ex) { FormUtil.ShowError(ex.Message); }
            finally { Cursor = Cursors.Default; }
        }

        private void BtnSubmit_Click(object sender, EventArgs e)
        {
            if (_step < 2)
            {
                FormUtil.ShowWarning("Vui lòng gửi mã OTP trước.");
                return;
            }
            _lblStatus.Text = "";
            Cursor = Cursors.WaitCursor;
            try
            {
                var result = _auth.ResetPassword(_txtEmail.Text, _txtOtp.Text, _txtPassword.Text, _txtConfirm.Text);
                if (result.Success)
                {
                    FormUtil.ShowSuccess(result.Message);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    _lblStatus.ForeColor = ThemeManager.Palette.Danger;
                    _lblStatus.Text = result.Message;
                }
            }
            catch (Exception ex) { FormUtil.ShowError(ex.Message); }
            finally { Cursor = Cursors.Default; }
        }
    }
}
