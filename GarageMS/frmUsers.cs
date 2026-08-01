using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.Data;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmUsers - Quản lý tài khoản người dùng (thêm, sửa, khóa/mở khóa, xóa).
    /// </summary>
    public partial class frmUsers : Form
    {
        private readonly UserService _service = new UserService();
        private readonly EmployeeService _empService = new EmployeeService();
        private readonly CustomerService _cusService = new CustomerService();

        private TextBox _txtSearch;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnLock, _btnDelete;

        public frmUsers()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý tài khoản";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 64, Tag = "card" };
            var title = ThemeManager.CreateTitle("QUẢN LÝ TÀI KHOẢN", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox
            {
                PlaceholderText = "Tìm kiếm tên đăng nhập, họ tên, email...",
                Font = new Font("Segoe UI", 10),
                Width = 280
            };
            _txtSearch.Location = new Point(20, 62);
            _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnLock = ThemeManager.CreateButton("Khóa/Mở khóa", "warning", 110);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);

            var x = 320;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnLock, _btnDelete })
            {
                b.Location = new Point(x, 55);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(SelectedUser());
            _btnLock.Click += BtnLock_Click;
            _btnDelete.Click += BtnDelete_Click;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Edit(SelectedUser()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            toolbar.Controls.Add(title);
            Controls.Add(body);
            Controls.Add(toolbar);
            Controls.Add(_txtSearch);
            Controls.Add(_btnAdd);
            Controls.Add(_btnEdit);
            Controls.Add(_btnLock);
            Controls.Add(_btnDelete);
        }

        private void LoadData(string keyword = null)
        {
            var list = _service.GetUsers(keyword);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|60|H",
                "Username|Tên đăng nhập|140",
                "FullName|Họ tên|160",
                "Email|Email|180",
                "Phone|Điện thoại|110",
                "RoleName|Vai trò|140",
                "IsActive|Hoạt động|90",
                "IsLocked|Bị khóa|80",
                "LastLoginAt|Đăng nhập cuối|150|D");
            _grid.Rows.Clear();
            foreach (var u in list)
            {
                _grid.Rows.Add(u.Id, u.Username, u.FullName, u.Email, u.Phone, u.RoleName,
                    u.IsActive ? "Có" : "Không", u.IsLocked ? "Có" : "Không", u.LastLoginAt);
            }
        }

        private UserAccount SelectedUser()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            var id = Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
            return _service.GetUsers().Find(u => u.Id == id);
        }

        private void Edit(UserAccount user)
        {
            using (var frm = new frmUserEdit(user, _service, _empService, _cusService))
            {
                if (frm.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
            }
        }

        private void BtnLock_Click(object sender, EventArgs e)
        {
            var u = SelectedUser();
            if (u == null) { FormUtil.ShowWarning("Vui lòng chọn tài khoản."); return; }
            if (u.Id == SessionContext.CurrentUserId) { FormUtil.ShowWarning("Không thể khóa tài khoản đang đăng nhập."); return; }

            var op = u.IsLocked ? _service.UnlockUser(u.Id) : _service.LockUser(u.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var u = SelectedUser();
            if (u == null) { FormUtil.ShowWarning("Vui lòng chọn tài khoản."); return; }
            if (!FormUtil.Confirm("Xóa tài khoản \"" + u.Username + "\"?", "Xác nhận xóa")) return;

            var op = _service.DeleteUser(u.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// frmUserEdit - Hộp thoại thêm/sửa tài khoản.
    /// </summary>
    public partial class frmUserEdit : Form
    {
        private readonly UserAccount _user;
        private readonly UserService _service;
        private readonly EmployeeService _empService;
        private readonly CustomerService _cusService;

        private TextBox _txtUsername, _txtFullName, _txtEmail, _txtPhone, _txtPassword;
        private ComboBox _cboRole, _cboEmployee, _cboCustomer;
        private CheckBox _chkActive;

        public frmUserEdit(UserAccount user, UserService service, EmployeeService empService, CustomerService cusService)
        {
            _user = user;
            _service = service;
            _empService = empService;
            _cusService = cusService;

            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Tài khoản người dùng";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 480);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtUsername = AddLabeledTextBox("Tên đăng nhập", y, _user != null);
            _txtFullName = AddLabeledTextBox("Họ và tên", y + 55, false);
            _txtEmail = AddLabeledTextBox("Email", y + 110, false);
            _txtPhone = AddLabeledTextBox("Số điện thoại", y + 165, false);
            _txtPassword = AddLabeledTextBox(_user == null ? "Mật khẩu tạm (để trống tự sinh)" : "Mật khẩu mới (để trống giữ nguyên)", y + 220, false);
            _txtPassword.UseSystemPasswordChar = true;

            _cboRole = AddLabeledCombo("Vai trò", y + 275);
            _cboEmployee = AddLabeledCombo("Liên kết nhân viên (tùy chọn)", y + 330);
            _cboCustomer = AddLabeledCombo("Liên kết khách hàng (tùy chọn)", y + 385);

            _chkActive = new CheckBox { Text = "Tài khoản hoạt động", AutoSize = true };
            _chkActive.Location = new Point(40, y + 420);

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(300, y + 415);
            btnSave.Click += BtnSave_Click;

            Controls.Add(_chkActive);
            Controls.Add(btnSave);
        }

        private TextBox AddLabeledTextBox(string label, int y, bool readOnly)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox
            {
                Location = new Point(40, y),
                Width = 380,
                Font = new Font("Segoe UI", 11),
                ReadOnly = readOnly
            };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private ComboBox AddLabeledCombo(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var cb = new ComboBox
            {
                Location = new Point(40, y),
                Width = 380,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 11)
            };
            Controls.Add(lbl);
            Controls.Add(cb);
            return cb;
        }

        private void LoadData()
        {
            // Vai trò
            _cboRole.Items.Clear();
            foreach (var r in _service.GetRoles()) _cboRole.Items.Add(r);
            _cboRole.DisplayMember = "Name";
            _cboRole.ValueMember = "Id";

            // Nhân viên
            _cboEmployee.Items.Clear();
            _cboEmployee.Items.Add(new Item(-1, "(Không liên kết)"));
            foreach (var e in _empService.Search()) _cboEmployee.Items.Add(new Item(e.Id, e.FullName + " - " + e.Code));
            _cboEmployee.DisplayMember = "Text";

            // Khách hàng
            _cboCustomer.Items.Clear();
            _cboCustomer.Items.Add(new Item(-1, "(Không liên kết)"));
            foreach (var c in _cusService.Search()) _cboCustomer.Items.Add(new Item(c.Id, c.FullName + " - " + c.Phone));
            _cboCustomer.DisplayMember = "Text";

            if (_user != null)
            {
                _txtUsername.Text = _user.Username;
                _txtFullName.Text = _user.FullName;
                _txtEmail.Text = _user.Email;
                _txtPhone.Text = _user.Phone;
                _chkActive.Checked = _user.IsActive;
                SelectCombo(_cboRole, _user.RoleId);
                SelectCombo(_cboEmployee, _user.EmployeeId ?? -1);
                SelectCombo(_cboCustomer, _user.CustomerId ?? -1);
            }
            else
            {
                _chkActive.Checked = true;
                _cboRole.SelectedIndex = 0;
                _cboEmployee.SelectedIndex = 0;
                _cboCustomer.SelectedIndex = 0;
            }
        }

        private void SelectCombo(ComboBox cb, int id)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] is Item it && it.Id == id) { cb.SelectedIndex = i; return; }
                if (cb.Items[i] is Role r && r.Id == id) { cb.SelectedIndex = i; return; }
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (_cboRole.SelectedItem == null) { FormUtil.ShowWarning("Vui lòng chọn vai trò."); return; }

            var u = new UserAccount
            {
                Id = _user?.Id ?? 0,
                Username = _txtUsername.Text.Trim(),
                FullName = _txtFullName.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Phone = _txtPhone.Text.Trim(),
                RoleId = ((Role)_cboRole.SelectedItem).Id,
                EmployeeId = _cboEmployee.SelectedItem is Item ei && ei.Id > 0 ? (int?)ei.Id : null,
                CustomerId = _cboCustomer.SelectedItem is Item ci && ci.Id > 0 ? (int?)ci.Id : null,
                IsActive = _chkActive.Checked
            };

            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _service.SaveUser(u, _user == null ? _txtPassword.Text : null);
                if (op.Success)
                {
                    FormUtil.ShowSuccess(op.Message);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else FormUtil.ShowWarning(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }

        private class Item
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public Item(int id, string text) { Id = id; Text = text; }
        }
    }
}
