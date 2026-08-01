using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmAttendance - Chấm công và bảng lương nhân viên.
    /// </summary>
    public partial class frmAttendance : Form
    {
        private readonly AttendanceService _svc = new AttendanceService();
        private readonly EmployeeService _emp = new EmployeeService();
        private TabControl _tabs;

        // Chấm công
        private DateTimePicker _dtpFrom, _dtpTo;
        private ComboBox _cboEmp;
        private DataGridView _gridAtt;
        private Button _btnCheckin, _btnDelAtt;

        // Lương
        private ComboBox _cboPeriod;
        private DataGridView _gridSalary;
        private Button _btnNewPeriod, _btnCalc, _btnPay, _btnBonus;

        public frmAttendance()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadEmployees();
            LoadPeriods();
            LoadAttendance();
            LoadSalaries();
        }

        private void InitializeComponent()
        {
            Text = "Chấm công & lương";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("CHẤM CÔNG & LƯƠNG", 16);
            title.Location = new Point(20, 12);

            _tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 5), Location = new Point(0, 50) };
            Controls.Add(title);
            Controls.Add(_tabs);

            // Tab chấm công
            var tabAtt = new TabPage("Chấm công");
            _dtpFrom = new DateTimePicker { Location = new Point(12, 10), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpTo = new DateTimePicker { Location = new Point(155, 10), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpFrom.Value = DateTime.Today.AddDays(-30);
            _dtpFrom.ValueChanged += (s, e) => LoadAttendance();
            _dtpTo.ValueChanged += (s, e) => LoadAttendance();

            _cboEmp = new ComboBox { Location = new Point(300, 10), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), DisplayMember = "Text" };
            _cboEmp.SelectedIndexChanged += (s, e) => LoadAttendance();

            _btnCheckin = ThemeManager.CreateButton("Điểm danh", "primary", 110, 32);
            _btnDelAtt = ThemeManager.CreateButton("Xóa", "danger", 80, 32);
            _btnCheckin.Location = new Point(500, 8);
            _btnDelAtt.Location = new Point(620, 8);
            _btnCheckin.Click += (s, e) => Checkin();
            _btnDelAtt.Click += BtnDeleteAtt_Click;

            _gridAtt = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            tabAtt.Controls.Add(_gridAtt);
            var topAtt = new Panel { Dock = DockStyle.Top, Height = 46 };
            topAtt.Controls.AddRange(new Control[] { _dtpFrom, _dtpTo, _cboEmp, _btnCheckin, _btnDelAtt });
            tabAtt.Controls.Add(topAtt);

            // Tab lương
            var tabSal = new TabPage("Bảng lương");
            _cboPeriod = new ComboBox { Location = new Point(12, 10), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), DisplayMember = "Text" };
            _cboPeriod.SelectedIndexChanged += (s, e) => LoadSalaries();

            _btnNewPeriod = ThemeManager.CreateButton("Kỳ lương mới", "outline", 120, 32);
            _btnCalc = ThemeManager.CreateButton("Tính lương", "primary", 110, 32);
            _btnPay = ThemeManager.CreateButton("Trả lương", "success", 100, 32);
            _btnBonus = ThemeManager.CreateButton("Thưởng/Phạt", "warning", 110, 32);
            _btnNewPeriod.Location = new Point(250, 8);
            _btnCalc.Location = new Point(380, 8);
            _btnPay.Location = new Point(500, 8);
            _btnBonus.Location = new Point(610, 8);
            _btnNewPeriod.Click += (s, e) => NewPeriod();
            _btnCalc.Click += (s, e) => Calculate();
            _btnPay.Click += (s, e) => PaySalary();
            _btnBonus.Click += (s, e) => BonusFine();

            _gridSalary = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            tabSal.Controls.Add(_gridSalary);
            var topSal = new Panel { Dock = DockStyle.Top, Height = 46 };
            topSal.Controls.AddRange(new Control[] { _cboPeriod, _btnNewPeriod, _btnCalc, _btnPay, _btnBonus });
            tabSal.Controls.Add(topSal);

            _tabs.TabPages.Add(tabAtt);
            _tabs.TabPages.Add(tabSal);
        }

        private void LoadEmployees()
        {
            _cboEmp.Items.Clear();
            _cboEmp.Items.Add(new ComboItem<Employee>(null, "(Tất cả NV)"));
            foreach (var e in _emp.GetAllIncludingInactive())
                _cboEmp.Items.Add(new ComboItem<Employee>(e, e.FullName));
            _cboEmp.SelectedIndex = 0;
        }

        private void LoadAttendance()
        {
            int? empId = (_cboEmp.SelectedItem as ComboItem<Employee>)?.Item?.Id;
            var list = _svc.GetAttendances(_dtpFrom.Value, _dtpTo.Value, empId);
            _gridAtt.Columns.Clear();
            FormUtil.SetupGrid(_gridAtt,
                "Id|ID|50|H",
                "EmployeeCode|Mã NV|80",
                "EmployeeName|Họ tên|170",
                "AttendanceDate|Ngày|100|S",
                "ShiftName|Ca|80",
                "CheckIn|Vào|80|D",
                "CheckOut|Ra|80|D",
                "IsLate|Đi muộn|70",
                "IsAbsent|Vắng|60",
                "WorkHours|Giờ công|80|N2",
                "Note|Ghi chú|140");
            _gridAtt.Rows.Clear();
            foreach (var a in list)
            {
                var idx = _gridAtt.Rows.Add(a.Id, a.EmployeeCode, a.EmployeeName, a.AttendanceDate, a.ShiftName, a.CheckIn, a.CheckOut,
                    a.IsLate ? "X" : "", a.IsAbsent ? "X" : "", a.WorkHours, a.Note);
                _gridAtt.Rows[idx].Tag = a.EmployeeId;
            }
        }

        private void LoadPeriods()
        {
            _cboPeriod.Items.Clear();
            foreach (var p in _svc.GetSalaryPeriods())
                _cboPeriod.Items.Add(new ComboItem<SalaryPeriod>(p, p.PeriodName + " (" + p.Status + ")"));
            if (_cboPeriod.Items.Count > 0) _cboPeriod.SelectedIndex = 0;
        }

        private void LoadSalaries()
        {
            int? pid = (_cboPeriod.SelectedItem as ComboItem<SalaryPeriod>)?.Item?.Id;
            var list = _svc.GetSalaries(pid);
            _gridSalary.Columns.Clear();
            FormUtil.SetupGrid(_gridSalary,
                "Id|ID|50|H",
                "EmployeeId|NV|60|H",
                "EmployeeCode|Mã NV|80",
                "EmployeeName|Họ tên|170",
                "WorkDays|Công|60",
                "BaseSalary|Lương CB|110|M",
                "OvertimePay|Tăng ca|100|M",
                "Allowance|Phụ cấp|100|M",
                "BonusAmount|Thưởng|90|M",
                "FineAmount|Phạt|90|M",
                "NetSalary|Thực lĩnh|120|M",
                "Status|Trạng thái|90",
                "PaidDate|Ngày trả|100|S");
            _gridSalary.Rows.Clear();
            foreach (var s in list)
                _gridSalary.Rows.Add(s.Id, s.EmployeeId, s.EmployeeCode, s.EmployeeName, s.WorkDays, s.BaseSalary, s.OvertimePay,
                    s.Allowance, s.BonusAmount, s.FineAmount, s.NetSalary, s.Status, s.PaidDate);
        }

        private void Checkin()
        {
            using (var dlg = new AttendanceEditDialog(_svc, _emp))
                if (dlg.ShowDialog() == DialogResult.OK) LoadAttendance();
        }

        private void BtnDeleteAtt_Click(object sender, EventArgs e)
        {
            if (_gridAtt.CurrentRow == null || _gridAtt.CurrentRow.Cells[2].Value == null) { FormUtil.ShowWarning("Vui lòng chọn dòng chấm công."); return; }
            var empName = _gridAtt.CurrentRow.Cells[2].Value.ToString();
            var date = _gridAtt.CurrentRow.Cells[3].Value;
            if (!(date is DateTime)) date = Convert.ToDateTime(date);
            if (!FormUtil.Confirm("Xóa chấm công của \"" + empName + "\" ngày " + ((DateTime)date).ToString("dd/MM/yyyy") + "?")) return;
            if (!(_gridAtt.CurrentRow.Tag is int empId)) { FormUtil.ShowError("Không xác định được nhân viên."); return; }
            var op = _svc.DeleteAttendance(empId, (DateTime)date);
            if (op.Success) LoadAttendance();
            else FormUtil.ShowError(op.Message);
        }

        private void NewPeriod()
        {
            using (var dlg = new SalaryPeriodDialog(_svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadPeriods();
        }

        private void Calculate()
        {
            var p = (_cboPeriod.SelectedItem as ComboItem<SalaryPeriod>)?.Item;
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn kỳ lương."); return; }
            if (!FormUtil.Confirm("Tính lương cho kỳ \"" + p.PeriodName + "\"?")) return;
            var op = _svc.CalculateSalary(p.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadSalaries(); LoadPeriods(); }
            else FormUtil.ShowError(op.Message);
        }

        private void PaySalary()
        {
            if (_gridSalary.CurrentRow == null || _gridSalary.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn nhân viên."); return; }
            var id = Convert.ToInt32(_gridSalary.CurrentRow.Cells[0].Value);
            if (!FormUtil.Confirm("Xác nhận trả lương cho \"" + _gridSalary.CurrentRow.Cells[2].Value + "\"?")) return;
            var op = _svc.PaySalary(id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadSalaries(); }
            else FormUtil.ShowError(op.Message);
        }

        private void BonusFine()
        {
            if (_gridSalary.CurrentRow == null || _gridSalary.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn nhân viên."); return; }
            var empId = Convert.ToInt32(_gridSalary.CurrentRow.Cells[1].Value);
            using (var dlg = new BonusFineDialog(_svc, empId))
                if (dlg.ShowDialog() == DialogResult.OK) LoadSalaries();
        }
    }

    /// <summary>
    /// AttendanceEditDialog - Điểm danh vào/ra ca cho nhân viên.
    /// </summary>
    public partial class AttendanceEditDialog : Form
    {
        private readonly AttendanceService _svc;
        private readonly EmployeeService _emp;
        private ComboBox _cboEmp, _cboShift;
        private DateTimePicker _dtpDate, _dtpIn, _dtpOut;
        private GTextBox _txtNote;

        public AttendanceEditDialog(AttendanceService svc, EmployeeService emp)
        {
            _svc = svc;
            _emp = emp;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Điểm danh";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 360);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboEmp = new ComboBox { Location = new Point(40, 40), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lbl1 = new Label { Text = "Nhân viên (*)", Location = new Point(40, 20), AutoSize = true };

            _cboShift = new ComboBox { Location = new Point(40, 100), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lbl2 = new Label { Text = "Ca làm", Location = new Point(40, 80), AutoSize = true };

            _dtpDate = new DateTimePicker { Location = new Point(260, 100), Width = 160, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };

            _dtpIn = new DateTimePicker { Location = new Point(40, 170), Width = 180, Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Font = new Font("Segoe UI", 11) };
            _dtpOut = new DateTimePicker { Location = new Point(240, 170), Width = 180, Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Font = new Font("Segoe UI", 11) };

            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Location = new Point(40, 230), Width = 380, Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(320, 290);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(210, 290);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lbl1, _cboEmp, lbl2, _cboShift, _dtpDate, _dtpIn, _dtpOut, _txtNote, btnSave, btnCancel });
        }

        private void LoadData()
        {
            foreach (var e in _emp.GetAllIncludingInactive())
                _cboEmp.Items.Add(new ComboItem<Employee>(e, e.FullName));
            if (_cboEmp.Items.Count > 0) _cboEmp.SelectedIndex = 0;

            foreach (var s in _emp.GetShifts())
                _cboShift.Items.Add(new ComboItem<Shift>(s, s.Name + " (" + s.StartTime + "-" + s.EndTime + ")"));
            if (_cboShift.Items.Count > 0) _cboShift.SelectedIndex = 0;

            _dtpIn.Value = DateTime.Today.AddHours(8);
            _dtpOut.Value = DateTime.Today.AddHours(17);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var emp = (_cboEmp.SelectedItem as ComboItem<Employee>)?.Item;
            var shift = (_cboShift.SelectedItem as ComboItem<Shift>)?.Item;
            if (emp == null) { FormUtil.ShowWarning("Vui lòng chọn nhân viên."); return; }
            var a = new Attendance
            {
                EmployeeId = emp.Id,
                ShiftId = shift?.Id,
                AttendanceDate = _dtpDate.Value,
                CheckIn = _dtpDate.Value.Date + _dtpIn.Value.TimeOfDay,
                CheckOut = _dtpDate.Value.Date + _dtpOut.Value.TimeOfDay,
                Note = _txtNote.Text.Trim()
            };
            var op = _svc.SaveAttendance(a);
            if (op.Success) { DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// SalaryPeriodDialog - Tạo kỳ lương mới.
    /// </summary>
    public partial class SalaryPeriodDialog : Form
    {
        private readonly AttendanceService _svc;
        private GTextBox _txtName;
        private DateTimePicker _dtpStart, _dtpEnd;

        public SalaryPeriodDialog(AttendanceService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Kỳ lương mới";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(420, 240);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _txtName = new GTextBox { PlaceholderText = "Tên kỳ lương", Location = new Point(40, 40), Width = 340, Font = new Font("Segoe UI", 11) };
            _dtpStart = new DateTimePicker { Location = new Point(40, 100), Width = 340, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };
            _dtpEnd = new DateTimePicker { Location = new Point(40, 150), Width = 340, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("TẠO", "primary", 110);
            btnSave.Location = new Point(280, 190);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtName, _dtpStart, _dtpEnd, btnSave });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text)) { FormUtil.ShowWarning("Vui lòng nhập tên kỳ lương."); return; }
            var p = new SalaryPeriod
            {
                PeriodName = _txtName.Text.Trim(),
                StartDate = _dtpStart.Value,
                EndDate = _dtpEnd.Value,
                Status = "OPEN"
            };
            var op = _svc.SaveSalaryPeriod(p);
            if (op.Success) { DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// BonusFineDialog - Ghi thưởng/phạt cho nhân viên.
    /// </summary>
    public partial class BonusFineDialog : Form
    {
        private readonly AttendanceService _svc;
        private readonly int _empId;
        private GTextBox _txtAmount, _txtReason;
        private ComboBox _cboType;

        public BonusFineDialog(AttendanceService svc, int empId)
        {
            _svc = svc;
            _empId = empId;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Thưởng / Phạt";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(400, 230);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboType = new ComboBox { Location = new Point(40, 40), Width = 320, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            _cboType.Items.AddRange(new[] { "BONUS", "FINE" });
            _cboType.SelectedIndex = 0;

            _txtAmount = new GTextBox { PlaceholderText = "Số tiền", Location = new Point(40, 90), Width = 320, Font = new Font("Segoe UI", 11) };
            _txtReason = new GTextBox { PlaceholderText = "Lý do", Location = new Point(40, 140), Width = 320, Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(250, 180);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _cboType, _txtAmount, _txtReason, btnSave });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(_txtAmount.Text, out var amount) || amount <= 0) { FormUtil.ShowWarning("Số tiền không hợp lệ."); return; }
            if (_cboType.SelectedItem.ToString() == "BONUS")
            {
                var op = _svc.SaveBonus(new Bonus { EmployeeId = _empId, Amount = amount, Reason = _txtReason.Text.Trim() });
                if (op.Success) { DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            }
            else
            {
                var op = _svc.SaveFine(new Fine { EmployeeId = _empId, Amount = amount, Reason = _txtReason.Text.Trim() });
                if (op.Success) { DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            }
        }
    }
}
