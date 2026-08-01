using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmChangePassword - Đổi mật khẩu tài khoản đang đăng nhập.
    /// </summary>
    public partial class frmChangePassword : Form
    {
        private readonly AuthService _auth = new AuthService();

        private TextBox _txtOld, _txtNew, _txtConfirm;

        public frmChangePassword()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Đổi mật khẩu - GARA MS";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(440, 360);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("ĐỔI MẬT KHẨU", 18);
            title.Location = new Point(40, 30);

            _txtOld = MakeInput(40, 90, "Mật khẩu hiện tại");
            _txtNew = MakeInput(40, 145, "Mật khẩu mới");
            _txtConfirm = MakeInput(40, 200, "Nhập lại mật khẩu mới");
            _txtOld.UseSystemPasswordChar = true;
            _txtNew.UseSystemPasswordChar = true;
            _txtConfirm.UseSystemPasswordChar = true;

            var btnSave = ThemeManager.CreateButton("LƯU MẬT KHẨU", "primary", 360, 42);
            btnSave.Location = new Point(40, 265);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { title, _txtOld, _txtNew, _txtConfirm, btnSave });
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

        private void BtnSave_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var result = _auth.ChangePassword(_txtOld.Text, _txtNew.Text, _txtConfirm.Text);
                if (result.Success)
                {
                    FormUtil.ShowSuccess(result.Message);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else FormUtil.ShowWarning(result.Message);
            }
            catch (Exception ex) { FormUtil.ShowError(ex.Message); }
            finally { Cursor = Cursors.Default; }
        }
    }
}
