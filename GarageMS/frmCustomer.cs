using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmCustomer - Quản lý khách hàng: danh sách, thêm/sửa, công nợ.
    /// </summary>
    public partial class frmCustomer : Form
    {
        private readonly CustomerService _svc = new CustomerService();
        private TextBox _txtSearch;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete, _btnDebt;

        public frmCustomer()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý khách hàng";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            var title = ThemeManager.CreateTitle("QUẢN LÝ KHÁCH HÀNG", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm tên, SĐT, email...", Width = 300, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);
            _btnDebt = ThemeManager.CreateButton("Công nợ", "warning", 110);

            var x = 340;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnDelete, _btnDebt })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(Selected());
            _btnDelete.Click += BtnDelete_Click;
            _btnDebt.Click += BtnDebt_Click;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Edit(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_btnAdd);
            Controls.Add(_btnEdit);
            Controls.Add(_btnDelete);
            Controls.Add(_btnDebt);
        }

        private void LoadData(string keyword = null)
        {
            var list = _svc.Search(keyword);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã KH|90",
                "FullName|Họ tên|170",
                "Gender|Giới tính|70",
                "Phone|SĐT|120",
                "Email|Email|160",
                "RankName|Hạng|90",
                "Points|Điểm|70",
                "TotalSpent|Tổng chi|120|M",
                "DebtAmount|Công nợ|120|M",
                "IsActive|Hoạt động|80");
            _grid.Rows.Clear();
            foreach (var c in list)
            {
                _grid.Rows.Add(c.Id, c.Code, c.FullName, c.Gender, c.Phone, c.Email,
                    c.RankName, c.Points, c.TotalSpent, c.DebtAmount, c.IsActive ? "Có" : "Không");
            }
        }

        private Customer Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            var id = Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
            return _svc.GetById(id);
        }

        private void Edit(Customer c)
        {
            using (var dlg = new CustomerEditDialog(c, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var c = Selected();
            if (c == null) { FormUtil.ShowWarning("Vui lòng chọn khách hàng."); return; }
            if (!FormUtil.Confirm("Xóa khách hàng \"" + c.FullName + "\"?", "Xác nhận xóa")) return;
            var op = _svc.Delete(c.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }

        private void BtnDebt_Click(object sender, EventArgs e)
        {
            var c = Selected();
            if (c == null) { FormUtil.ShowWarning("Vui lòng chọn khách hàng."); return; }
            using (var dlg = new CustomerDebtDialog(c, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }
    }

    /// <summary>
    /// CustomerEditDialog - Thêm/sửa khách hàng.
    /// </summary>
    public partial class CustomerEditDialog : Form
    {
        private readonly Customer _cust;
        private readonly CustomerService _svc;
        private GTextBox _txtCode, _txtName, _txtPhone, _txtEmail, _txtAddress, _txtIdNumber, _txtNote;
        private ComboBox _cboGender, _cboRank;
        private DateTimePicker _dtpBirthday;
        private CheckBox _chkActive;

        public CustomerEditDialog(Customer cust, CustomerService svc)
        {
            _cust = cust;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Khách hàng";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(500, 540);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtCode = AddText("Mã khách hàng", y, true);
            _txtName = AddText("Họ và tên (*)", y + 55, false);
            _txtPhone = AddText("Số điện thoại (*)", y + 110, false);
            _txtEmail = AddText("Email", y + 165, false);

            _cboGender = AddCombo("Giới tính", y + 220, 180);
            _dtpBirthday = AddDate("Ngày sinh", y + 265);

            _cboRank = AddCombo("Hạng thành viên", y + 310, 180);
            _txtIdNumber = AddText("Số CMND/CCCD", y + 355, false);

            _txtAddress = AddText("Địa chỉ", y + 410, false);

            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(300, y + 20), Checked = true };
            _txtNote = new GTextBox
            {
                PlaceholderText = "Ghi chú",
                Location = new Point(40, y + 455),
                Width = 380,
                Height = 40,
                Multiline = true,
                Font = new Font("Segoe UI", 10)
            };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(360, y + 470);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _chkActive, _txtNote, btnSave });
        }

        private GTextBox AddText(string label, int y, bool readOnly)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 380, Font = new Font("Segoe UI", 11), ReadOnly = readOnly };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private ComboBox AddCombo(string label, int y, int width)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var cb = new ComboBox { Location = new Point(40, y), Width = width, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(cb);
            return cb;
        }

        private DateTimePicker AddDate(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(230, y - 20), AutoSize = true };
            var dtp = new DateTimePicker { Location = new Point(230, y), Width = 190, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(dtp);
            return dtp;
        }

        private void LoadValues()
        {
            _cboGender.Items.AddRange(new[] { "", "Nam", "Nữ", "Khác" });
            _cboRank.Items.Clear();
            _cboRank.Items.Add(new RankItem(-1, "(Mặc định)"));
            foreach (var r in _svc.GetRanks()) _cboRank.Items.Add(new RankItem(r.Id, r.Name));
            _cboRank.DisplayMember = "Text";

            if (_cust == null)
            {
                _txtCode.Text = _svc.GetNextCode();
                _cboGender.SelectedIndex = 0;
                _cboRank.SelectedIndex = 0;
                _dtpBirthday.Value = new DateTime(1990, 1, 1);
                return;
            }

            _txtCode.Text = _cust.Code;
            _txtName.Text = _cust.FullName;
            _txtPhone.Text = _cust.Phone;
            _txtEmail.Text = _cust.Email;
            _txtAddress.Text = _cust.Address;
            _txtIdNumber.Text = _cust.IdNumber;
            _txtNote.Text = _cust.Note;
            _chkActive.Checked = _cust.IsActive;
            _cboGender.SelectedItem = _cust.Gender;
            if (_cust.Birthday.HasValue) _dtpBirthday.Value = _cust.Birthday.Value;
            SelectRank(_cust.MembershipRankId ?? -1);
        }

        private void SelectRank(int id)
        {
            for (int i = 0; i < _cboRank.Items.Count; i++)
                if (((RankItem)_cboRank.Items[i]).Id == id) { _cboRank.SelectedIndex = i; return; }
            _cboRank.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var c = new Customer
            {
                Id = _cust?.Id ?? 0,
                Code = _txtCode.Text.Trim(),
                FullName = _txtName.Text.Trim(),
                Gender = _cboGender.SelectedItem?.ToString() ?? "",
                Birthday = _dtpBirthday.Checked ? (DateTime?)_dtpBirthday.Value : null,
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Address = _txtAddress.Text.Trim(),
                IdNumber = _txtIdNumber.Text.Trim(),
                MembershipRankId = (_cboRank.SelectedItem as RankItem)?.Id > 0 ? (int?)((_cboRank.SelectedItem) as RankItem).Id : null,
                Note = _txtNote.Text.Trim(),
                IsActive = _chkActive.Checked
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Save(c);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowWarning(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }

        private class RankItem
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public RankItem(int id, string text) { Id = id; Text = text; }
        }
    }

    /// <summary>
    /// CustomerDebtDialog - Xem lịch sử và điều chỉnh công nợ khách hàng.
    /// </summary>
    public partial class CustomerDebtDialog : Form
    {
        private readonly Customer _cust;
        private readonly CustomerService _svc;
        private DataGridView _grid;
        private Label _lblDebt;
        private GTextBox _txtAmount, _txtNote;

        public CustomerDebtDialog(Customer cust, CustomerService svc)
        {
            _cust = cust;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Công nợ - " + _cust?.FullName;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(720, 500);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _lblDebt = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = ThemeManager.Palette.Danger,
                Text = "Công nợ hiện tại: " + FormUtil.FormatVnd(_cust.DebtAmount),
                Padding = new Padding(15, 10, 0, 0)
            };

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            FormUtil.SetupGrid(_grid,
                "Date|Ngày|130|H|D",
                "Type|Loại|100",
                "Debit|Phát sinh|130|M",
                "Credit|Thu hồi|130|M",
                "Balance|Số dư|130|M",
                "Note|Ghi chú|200");

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(15, 10, 15, 10), Tag = "card" };
            _txtAmount = new GTextBox { PlaceholderText = "Số tiền thu (nhập số)", Width = 160, Font = new Font("Segoe UI", 11) };
            _txtAmount.Location = new Point(15, 15);
            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Width = 260, Font = new Font("Segoe UI", 11) };
            _txtNote.Location = new Point(190, 15);

            var btnCollect = ThemeManager.CreateButton("Thu tiền", "success", 110);
            btnCollect.Location = new Point(470, 12);
            btnCollect.Click += BtnCollect_Click;
            var btnClose = ThemeManager.CreateButton("Đóng", "outline", 90);
            btnClose.Location = new Point(590, 12);
            btnClose.Click += (s, e) => Close();

            bottom.Controls.AddRange(new Control[] { _txtAmount, _txtNote, btnCollect, btnClose });

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(_lblDebt);
        }

        private void LoadData()
        {
            var rows = _svc.GetDebtTransactions(_cust.Id);
            _grid.Rows.Clear();
            foreach (var r in rows)
            {
                _grid.Rows.Add(r.TransactionDate, r.TypeDisplay,
                    r.DebitAmount, r.CreditAmount, r.BalanceAfter, r.Note);
            }
        }

        private void BtnCollect_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(_txtAmount.Text, out var amount) || amount <= 0)
            {
                FormUtil.ShowWarning("Vui lòng nhập số tiền hợp lệ.");
                return;
            }
            var op = _svc.AdjustDebt(_cust.Id, amount, _txtNote.Text.Trim());
            if (op.Success)
            {
                FormUtil.ShowSuccess(op.Message);
                _lblDebt.Text = "Công nợ hiện tại: " + FormUtil.FormatVnd(_svc.GetById(_cust.Id).DebtAmount);
                LoadData();
            }
            else FormUtil.ShowError(op.Message);
        }
    }
}
