using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmEmployee - Quản lý nhân sự: danh sách, thêm/sửa, phòng ban/chức danh.
    /// </summary>
    public partial class frmEmployee : Form
    {
        private readonly EmployeeService _svc = new EmployeeService();
        private GTextBox _txtSearch;
        private ComboBox _cboDept;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete;

        public frmEmployee()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadDepartments();
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý nhân sự";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ NHÂN SỰ", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm tên, mã NV, SĐT...", Width = 280, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData();

            _cboDept = new ComboBox { Location = new Point(315, 60), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboDept.SelectedIndexChanged += (s, e) => LoadData();

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);
            var x = 510;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnDelete })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(Selected());
            _btnDelete.Click += BtnDelete_Click;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Edit(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_cboDept);
            Controls.Add(_btnAdd);
            Controls.Add(_btnEdit);
            Controls.Add(_btnDelete);
        }

        private void LoadDepartments()
        {
            _cboDept.Items.Add(new ComboItem<Department>(null, "(Tất cả phòng ban)"));
            foreach (var d in _svc.GetDepartments())
                _cboDept.Items.Add(new ComboItem<Department>(d, d.Name));
            _cboDept.DisplayMember = "Text";
            _cboDept.SelectedIndex = 0;
        }

        private void LoadData()
        {
            int? deptId = (_cboDept.SelectedItem as ComboItem<Department>)?.Item?.Id;
            var list = _svc.Search(_txtSearch.Text, deptId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã NV|90",
                "FullName|Họ tên|170",
                "Gender|GT|50",
                "Phone|SĐT|120",
                "DepartmentName|Phòng ban|130",
                "PositionName|Chức danh|130",
                "BaseSalary|Lương cơ bản|120|M",
                "HireDate|Ngày vào|100|S",
                "Status|Trạng thái|100",
                "IsActive|Hoạt động|80");
            _grid.Rows.Clear();
            foreach (var e in list)
                _grid.Rows.Add(e.Id, e.Code, e.FullName, e.Gender, e.Phone, e.DepartmentName, e.PositionName, e.BaseSalary, e.HireDate, e.Status, e.IsActive ? "Có" : "Không");
        }

        private Employee Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void Edit(Employee e)
        {
            using (var dlg = new EmployeeEditDialog(e, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) { LoadDepartments(); LoadData(); }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var emp = Selected();
            if (emp == null) { FormUtil.ShowWarning("Vui lòng chọn nhân viên."); return; }
            if (!FormUtil.Confirm("Xóa nhân viên \"" + emp.FullName + "\"?")) return;
            var op = _svc.Delete(emp.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// EmployeeEditDialog - Thêm/sửa nhân viên.
    /// </summary>
    public partial class EmployeeEditDialog : Form
    {
        private readonly Employee _emp;
        private readonly EmployeeService _svc;
        private GTextBox _txtCode, _txtName, _txtPhone, _txtIdNumber, _txtBase, _txtPayRate;
        private ComboBox _cboGender, _cboDept, _cboPos, _cboStatus;
        private DateTimePicker _dtpBirth, _dtpHire;

        public EmployeeEditDialog(Employee emp, EmployeeService svc)
        {
            _emp = emp;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Nhân viên";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(540, 640);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtCode = AddText("Mã nhân viên", y, true);
            _txtName = AddText("Họ và tên (*)", y + 55, false);
            _txtPhone = AddText("Số điện thoại", y + 110, false);

            _cboGender = AddCombo("Giới tính", y + 165, 140);
            _cboGender.Items.AddRange(new[] { "", "Nam", "Nữ", "Khác" });
            _dtpBirth = AddDate("Ngày sinh", y + 210);

            _cboDept = AddCombo("Phòng ban", y + 265, 200);
            _cboPos = AddCombo("Chức danh", y + 310, 200);
            _dtpHire = AddDate("Ngày vào làm", y + 355);

            _txtBase = AddText("Lương cơ bản", y + 410, false);
            _txtPayRate = AddText("Hệ số lương", y + 465, false);

            _cboStatus = AddCombo("Trạng thái", y + 520, 200);
            _cboStatus.Items.AddRange(new[] { "WORKING", "ON_LEAVE", "TERMINATED" });

            _txtIdNumber = AddText("Số CMND/CCCD", y + 575, false);

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(390, y + 575);
            btnSave.Click += BtnSave_Click;

            Controls.Add(btnSave);
        }

        private GTextBox AddText(string label, int y, bool readOnly)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 440, Font = new Font("Segoe UI", 11), ReadOnly = readOnly };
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
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var dtp = new DateTimePicker { Location = new Point(40, y), Width = 190, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(dtp);
            return dtp;
        }

        private void LoadValues()
        {
            _cboDept.Items.Add(new ComboItem<Department>(null, "(Không)"));
            foreach (var d in _svc.GetDepartments())
                _cboDept.Items.Add(new ComboItem<Department>(d, d.Name));
            _cboDept.DisplayMember = "Text";
            _cboDept.SelectedIndexChanged += (s, e) => LoadPositions();
            LoadPositions();

            if (_emp == null)
            {
                _txtCode.Text = "";
                _cboGender.SelectedIndex = 0;
                _cboStatus.SelectedIndex = 0;
                _dtpBirth.Value = new DateTime(1990, 1, 1);
                _dtpHire.Value = DateTime.Today;
                _txtPayRate.Text = "1";
                return;
            }

            _txtCode.Text = _emp.Code;
            _txtName.Text = _emp.FullName;
            _txtPhone.Text = _emp.Phone;
            _txtIdNumber.Text = _emp.IdNumber;
            _txtBase.Text = _emp.BaseSalary.ToString("0");
            _txtPayRate.Text = _emp.PayRate.ToString("0.##");
            _cboGender.SelectedItem = _emp.Gender;
            _cboStatus.SelectedItem = _emp.Status;
            if (_emp.Birthday.HasValue) _dtpBirth.Value = _emp.Birthday.Value;
            if (_emp.HireDate.HasValue) _dtpHire.Value = _emp.HireDate.Value;
            SelectCombo(_cboDept, _emp.DepartmentId);
            SelectCombo(_cboPos, _emp.PositionId);
        }

        private void LoadPositions()
        {
            _cboPos.Items.Clear();
            _cboPos.Items.Add(new ComboItem<Position>(null, "(Không)"));
            var dept = (_cboDept.SelectedItem as ComboItem<Department>)?.Item;
            foreach (var p in _svc.GetPositions(dept?.Id))
                _cboPos.Items.Add(new ComboItem<Position>(p, p.Name));
            _cboPos.DisplayMember = "Text";
            if (_cboPos.Items.Count > 0) _cboPos.SelectedIndex = 0;
        }

        private void SelectCombo(ComboBox cb, int? id)
        {
            if (cb.Items.Count == 0) return;
            if (!id.HasValue) { cb.SelectedIndex = 0; return; }
            for (int i = 0; i < cb.Items.Count; i++)
            {
                var item = cb.Items[i];
                var idProp = item.GetType().GetProperty("Item");
                if (idProp != null && idProp.GetValue(item) is BaseDto b && b.Id == id.Value)
                { cb.SelectedIndex = i; return; }
            }
            cb.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text)) { FormUtil.ShowWarning("Vui lòng nhập họ tên."); return; }
            decimal.TryParse(_txtBase.Text, out var baseSal);
            decimal.TryParse(_txtPayRate.Text, out var payRate);
            var emp = new Employee
            {
                Id = _emp?.Id ?? 0,
                Code = _emp?.Code ?? _txtCode.Text.Trim(),
                FullName = _txtName.Text.Trim(),
                Gender = _cboGender.SelectedItem?.ToString() ?? "",
                Phone = _txtPhone.Text.Trim(),
                IdNumber = _txtIdNumber.Text.Trim(),
                Birthday = _dtpBirth.Checked ? (DateTime?)_dtpBirth.Value : null,
                HireDate = _dtpHire.Checked ? (DateTime?)_dtpHire.Value : null,
                DepartmentId = (_cboDept.SelectedItem as ComboItem<Department>)?.Item?.Id,
                PositionId = (_cboPos.SelectedItem as ComboItem<Position>)?.Item?.Id,
                BaseSalary = baseSal,
                PayRate = payRate,
                Status = _cboStatus.SelectedItem?.ToString() ?? "WORKING",
                IsActive = true
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Save(emp);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowWarning(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }
    }
}
