using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmSettings - Thông tin gara và cấu hình hệ thống.
    /// </summary>
    public partial class frmSettings : Form
    {
        private readonly SystemService _svc = new SystemService();
        private TabControl _tabs;

        private GTextBox _txtName, _txtAddress, _txtPhone, _txtHotline, _txtEmail, _txtTax, _txtWebsite, _txtSlogan, _txtBank, _txtBankName, _txtBankBranch, _txtFooter, _txtReg;
        private Button _btnSaveInfo;

        private DataGridView _gridConfig;
        private GTextBox _txtKey, _txtValue;

        public frmSettings()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadInfo();
            LoadConfigs();
        }

        private void InitializeComponent()
        {
            Text = "Cấu hình hệ thống";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("CẤU HÌNH HỆ THỐNG", 16);
            title.Location = new Point(20, 12);

            _tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 5) };
            Controls.Add(title);
            Controls.Add(_tabs);

            // Tab thông tin gara
            var tabInfo = new TabPage("Thông tin gara");
            var y = 30;
            _txtName = AddInfoText(tabInfo, "Tên gara (*)", y);
            _txtSlogan = AddInfoText(tabInfo, "Khẩu hiệu", y + 55);
            _txtAddress = AddInfoText(tabInfo, "Địa chỉ", y + 110);
            _txtPhone = AddInfoText(tabInfo, "Điện thoại", y + 165);
            _txtHotline = AddInfoText(tabInfo, "Hotline", y + 220);
            _txtEmail = AddInfoText(tabInfo, "Email", y + 275);
            _txtWebsite = AddInfoText(tabInfo, "Website", y + 330);
            _txtTax = AddInfoText(tabInfo, "Mã số thuế", y + 385);
            _txtReg = AddInfoText(tabInfo, "Số đăng ký KD", y + 440);
            _txtBank = AddInfoText(tabInfo, "Số tài khoản", y + 495);
            _txtBankName = AddInfoText(tabInfo, "Ngân hàng", y + 550);
            _txtBankBranch = AddInfoText(tabInfo, "Chi nhánh", y + 605);
            _txtFooter = AddInfoText(tabInfo, "Chân trang hóa đơn", y + 660);

            _btnSaveInfo = ThemeManager.CreateButton("LƯU THÔNG TIN", "primary", 150);
            _btnSaveInfo.Location = new Point(400, y + 720);
            _btnSaveInfo.Click += BtnSaveInfo_Click;
            tabInfo.Controls.Add(_btnSaveInfo);
            tabInfo.AutoScroll = true;

            // Tab cấu hình
            var tabCfg = new TabPage("Cấu hình");
            _gridConfig = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            tabCfg.Controls.Add(_gridConfig);
            var top = new Panel { Dock = DockStyle.Top, Height = 90 };
            _txtKey = new GTextBox { PlaceholderText = "Khóa (vd: InvoiceTaxPercent)", Location = new Point(12, 10), Width = 260, Font = new Font("Segoe UI", 10) };
            _txtValue = new GTextBox { PlaceholderText = "Giá trị", Location = new Point(285, 10), Width = 200, Font = new Font("Segoe UI", 10) };
            var btnAdd = ThemeManager.CreateButton("Thêm/Cập nhật", "primary", 130, 32);
            btnAdd.Location = new Point(500, 8);
            btnAdd.Click += (s, e) => AddConfig();
            top.Controls.AddRange(new Control[] { _txtKey, _txtValue, btnAdd });
            tabCfg.Controls.Add(top);

            _tabs.TabPages.Add(tabInfo);
            _tabs.TabPages.Add(tabCfg);
        }

        private GTextBox AddInfoText(TabPage page, string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 440, Font = new Font("Segoe UI", 11) };
            page.Controls.Add(lbl);
            page.Controls.Add(tb);
            return tb;
        }

        private void LoadInfo()
        {
            var g = _svc.GetGarageInfo();
            if (g == null) return;
            _txtName.Text = g.Name;
            _txtSlogan.Text = g.Slogan;
            _txtAddress.Text = g.Address;
            _txtPhone.Text = g.Phone;
            _txtHotline.Text = g.Hotline;
            _txtEmail.Text = g.Email;
            _txtWebsite.Text = g.Website;
            _txtTax.Text = g.TaxCode;
            _txtReg.Text = g.RegistrationNo;
            _txtBank.Text = g.BankAccount;
            _txtBankName.Text = g.BankName;
            _txtBankBranch.Text = g.BankBranch;
            _txtFooter.Text = g.InvoiceFooter;
        }

        private void BtnSaveInfo_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text)) { FormUtil.ShowWarning("Vui lòng nhập tên gara."); return; }
            var g = new GarageInfo
            {
                Name = _txtName.Text.Trim(),
                Slogan = _txtSlogan.Text.Trim(),
                Address = _txtAddress.Text.Trim(),
                Phone = _txtPhone.Text.Trim(),
                Hotline = _txtHotline.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Website = _txtWebsite.Text.Trim(),
                TaxCode = _txtTax.Text.Trim(),
                RegistrationNo = _txtReg.Text.Trim(),
                BankAccount = _txtBank.Text.Trim(),
                BankName = _txtBankName.Text.Trim(),
                BankBranch = _txtBankBranch.Text.Trim(),
                InvoiceFooter = _txtFooter.Text.Trim()
            };
            var op = _svc.SaveGarageInfo(g);
            if (op.Success) FormUtil.ShowSuccess(op.Message);
            else FormUtil.ShowError(op.Message);
        }

        private void LoadConfigs()
        {
            var list = _svc.GetConfigs();
            _gridConfig.Columns.Clear();
            FormUtil.SetupGrid(_gridConfig,
                "Id|ID|50|H",
                "ConfigKey|Khóa|220",
                "ConfigValue|Giá trị|200",
                "Description|Mô tả|280",
                "DataType|Kiểu|80");
            _gridConfig.Rows.Clear();
            foreach (var c in list)
                _gridConfig.Rows.Add(c.Id, c.ConfigKey, c.ConfigValue, c.Description, c.DataType);
        }

        private void AddConfig()
        {
            if (string.IsNullOrWhiteSpace(_txtKey.Text)) { FormUtil.ShowWarning("Vui lòng nhập khóa cấu hình."); return; }
            var op = _svc.SaveConfig(_txtKey.Text.Trim(), _txtValue.Text, null, "STRING");
            if (op.Success) { FormUtil.ShowSuccess(op.Message); _txtKey.Text = ""; _txtValue.Text = ""; LoadConfigs(); }
            else FormUtil.ShowError(op.Message);
        }
    }
}
