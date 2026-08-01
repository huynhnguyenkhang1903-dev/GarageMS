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
    /// frmAppointment - Quản lý lịch hẹn khách hàng.
    /// </summary>
    public partial class frmAppointment : Form
    {
        private readonly InvoiceService _svc = new InvoiceService();
        private readonly CustomerService _cus = new CustomerService();
        private readonly VehicleService _veh = new VehicleService();
        private GTextBox _txtSearch;
        private ComboBox _cboStatus;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete;

        public frmAppointment()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Lịch hẹn";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ LỊCH HẸN", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã, khách hàng...", Width = 260, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData();

            _cboStatus = new ComboBox { Location = new Point(295, 60), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboStatus.Items.Add("(Tất cả)");
            _cboStatus.Items.AddRange(new[] { "SCHEDULED", "CONFIRMED", "COMPLETED", "CANCELLED" });
            _cboStatus.SelectedIndex = 0;
            _cboStatus.SelectedIndexChanged += (s, e) => LoadData();

            _btnAdd = ThemeManager.CreateButton(SessionContext.IsCustomer ? "Tạo lịch hẹn" : "Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Hủy hẹn", "danger", 90);
            var x = 470;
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
            Controls.Add(_cboStatus);
            Controls.Add(_btnAdd);
            Controls.Add(_btnEdit);
            Controls.Add(_btnDelete);
        }

        private void LoadData()
        {
            string status = _cboStatus.SelectedIndex <= 0 ? null : _cboStatus.SelectedItem.ToString();
            var list = _svc.SearchAppointments(_txtSearch.Text, status, SessionContext.ScopeCustomerId, null, null);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã hẹn|100",
                "CustomerName|Khách hàng|180",
                "CustomerPhone|SĐT|120",
                "PlateNumber|Biển số|100",
                "AppointmentDate|Thời gian hẹn|140|D",
                "Reason|Lý do|180",
                "Status|Trạng thái|100",
                "Note|Ghi chú|140");
            _grid.Rows.Clear();
            foreach (var a in list)
                _grid.Rows.Add(a.Id, a.Code, a.CustomerName, a.CustomerPhone, a.PlateNumber, a.AppointmentDate, a.Reason, a.Status, a.Note);
        }

        private Appointment Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            var id = Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
            foreach (var a in _svc.SearchAppointments("", null, SessionContext.ScopeCustomerId, null, null))
                if (a.Id == id) return a;
            return null;
        }

        private void Edit(Appointment a)
        {
            using (var dlg = new AppointmentEditDialog(a, _svc, _cus, _veh))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var a = Selected();
            if (a == null) { FormUtil.ShowWarning("Vui lòng chọn lịch hẹn."); return; }
            if (!FormUtil.Confirm("Hủy lịch hẹn với khách \"" + a.CustomerName + "\"?")) return;
            a.Status = "CANCELLED";
            var op = _svc.SaveAppointment(a);
            if (op.Success) { FormUtil.ShowSuccess("Đã hủy lịch hẹn."); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// AppointmentEditDialog - Thêm/sửa lịch hẹn.
    /// </summary>
    public partial class AppointmentEditDialog : Form
    {
        private readonly Appointment _app;
        private readonly InvoiceService _svc;
        private readonly CustomerService _cus;
        private readonly VehicleService _veh;
        private ComboBox _cboCustomer, _cboVehicle, _cboStatus;
        private DateTimePicker _dtpDate;
        private GTextBox _txtReason, _txtNote;

        public AppointmentEditDialog(Appointment app, InvoiceService svc, CustomerService cus, VehicleService veh)
        {
            _app = app;
            _svc = svc;
            _cus = cus;
            _veh = veh;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Lịch hẹn";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(480, 380);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboCustomer = new ComboBox { Location = new Point(40, 40), Width = 400, DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false, DropDownHeight = 220, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            _cboCustomer.SelectedIndexChanged += (s, e) => LoadVehicles();
            var lbl1 = new Label { Text = "Khách hàng (*)", Location = new Point(40, 20), AutoSize = true };

            _cboVehicle = new ComboBox { Location = new Point(40, 100), Width = 400, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lbl2 = new Label { Text = "Xe", Location = new Point(40, 80), AutoSize = true };

            _dtpDate = new DateTimePicker { Location = new Point(40, 160), Width = 400, Font = new Font("Segoe UI", 11) };
            var lbl3 = new Label { Text = "Thời gian hẹn (*)", Location = new Point(40, 140), AutoSize = true };

            _cboStatus = new ComboBox { Location = new Point(40, 220), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            _cboStatus.Items.AddRange(new[] { "SCHEDULED", "CONFIRMED", "COMPLETED", "CANCELLED" });
            var lbl4 = new Label { Text = "Trạng thái", Location = new Point(40, 200), AutoSize = true };

            _txtReason = new GTextBox { PlaceholderText = "Lý do hẹn", Location = new Point(40, 280), Width = 400, Font = new Font("Segoe UI", 11) };
            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Location = new Point(40, 320), Width = 400, Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(330, 350);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { lbl1, _cboCustomer, lbl2, _cboVehicle, lbl3, _dtpDate, lbl4, _cboStatus, _txtReason, _txtNote, btnSave });
        }

        private void LoadValues()
        {
            foreach (var c in _cus.Search(""))
                _cboCustomer.Items.Add(new ComboItem<Customer>(c, c.FullName + " (" + c.Phone + ")"));

            if (SessionContext.IsCustomer)
            {
                _cboCustomer.Enabled = false;
                _cboCustomer.Items.Clear();
                foreach (var c in _cus.Search(""))
                    if (c.Id == (SessionContext.CurrentCustomerId ?? -1))
                        _cboCustomer.Items.Add(new ComboItem<Customer>(c, c.FullName + " (" + c.Phone + ")"));
                if (_cboCustomer.Items.Count > 0) _cboCustomer.SelectedIndex = 0;
            }

            if (_app == null)
            {
                if (_cboCustomer.Items.Count > 0) _cboCustomer.SelectedIndex = 0;
                _dtpDate.Value = DateTime.Today.AddDays(1).AddHours(9);
                _cboStatus.SelectedIndex = 0;
                return;
            }
            SelectCombo(_cboCustomer, _app.CustomerId);
            LoadVehicles();
            SelectCombo(_cboVehicle, _app.VehicleId);
            if (_app.AppointmentDate.HasValue) _dtpDate.Value = _app.AppointmentDate.Value;
            SelectText(_cboStatus, _app.Status);
            _txtReason.Text = _app.Reason;
            _txtNote.Text = _app.Note;
        }

        private void LoadVehicles()
        {
            _cboVehicle.Items.Clear();
            var cus = (_cboCustomer.SelectedItem as ComboItem<Customer>)?.Item;
            if (cus == null) return;
            foreach (var v in _veh.GetByCustomer(cus.Id))
                _cboVehicle.Items.Add(new ComboItem<Vehicle>(v, v.PlateNumber + " - " + v.BrandName + " " + v.ModelName));
        }

        private void SelectCombo(ComboBox cb, int? id)
        {
            if (!id.HasValue) { if (cb.Items.Count > 0) cb.SelectedIndex = 0; return; }
            for (int i = 0; i < cb.Items.Count; i++)
            {
                var p = cb.Items[i].GetType().GetProperty("Item");
                if (p != null && p.GetValue(cb.Items[i]) is BaseDto b && b.Id == id.Value) { cb.SelectedIndex = i; return; }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void SelectText(ComboBox cb, string text)
        {
            for (int i = 0; i < cb.Items.Count; i++)
                if (cb.Items[i].ToString() == text) { cb.SelectedIndex = i; return; }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var cus = (_cboCustomer.SelectedItem as ComboItem<Customer>)?.Item;
            var veh = (_cboVehicle.SelectedItem as ComboItem<Vehicle>)?.Item;
            if (cus == null) { FormUtil.ShowWarning("Vui lòng chọn khách hàng."); return; }
            var a = new Appointment
            {
                Id = _app?.Id ?? 0,
                CustomerId = cus.Id,
                VehicleId = veh?.Id,
                AppointmentDate = _dtpDate.Value,
                Reason = _txtReason.Text.Trim(),
                Status = _cboStatus.SelectedItem?.ToString() ?? "SCHEDULED",
                Note = _txtNote.Text.Trim()
            };
            var op = _svc.SaveAppointment(a);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowWarning(op.Message);
        }
    }
}
