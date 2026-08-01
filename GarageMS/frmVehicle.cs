using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.Data;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmVehicle - Quản lý phương tiện khách hàng.
    /// </summary>
    public partial class frmVehicle : Form
    {
        private readonly VehicleService _svc = new VehicleService();
        private readonly CustomerService _cusSvc = new CustomerService();
        private TextBox _txtSearch;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete, _btnHistory;

        public frmVehicle()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý phương tiện";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ PHƯƠNG TIỆN", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm biển số, VIN, chủ xe...", Width = 300, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);
            _btnHistory = ThemeManager.CreateButton("Lịch sử sửa chữa", "warning", 130);

            var x = 340;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnDelete, _btnHistory })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(Selected());
            _btnDelete.Click += BtnDelete_Click;
            _btnHistory.Click += BtnHistory_Click;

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
            Controls.Add(_btnHistory);
        }

        private void LoadData(string keyword = null)
        {
            var list = _svc.Search(keyword, SessionContext.ScopeCustomerId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "PlateNumber|Biển số|110",
                "BrandName|Hãng|100",
                "ModelName|Dòng xe|130",
                "Color|Màu|70",
                "YearManufacture|Năm|60",
                "Mileage|Số KM|90|M",
                "CustomerName|Chủ xe|150",
                "CustomerPhone|SĐT chủ|120",
                "FuelType|Nhiên liệu|80",
                "Gearbox|Hộp số|70");
            _grid.Rows.Clear();
            foreach (var v in list)
            {
                _grid.Rows.Add(v.Id, v.PlateNumber, v.BrandName, v.ModelName, v.Color,
                    v.YearManufacture, v.Mileage, v.CustomerName, v.CustomerPhone, v.FuelType, v.Gearbox);
            }
        }

        private Vehicle Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void Edit(Vehicle v)
        {
            using (var dlg = new VehicleEditDialog(v, _svc, _cusSvc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var v = Selected();
            if (v == null) { FormUtil.ShowWarning("Vui lòng chọn phương tiện."); return; }
            if (!FormUtil.Confirm("Xóa xe " + v.PlateNumber + "?", "Xác nhận xóa")) return;
            var op = _svc.Delete(v.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }

        private void BtnHistory_Click(object sender, EventArgs e)
        {
            var v = Selected();
            if (v == null) { FormUtil.ShowWarning("Vui lòng chọn phương tiện."); return; }
            using (var dlg = new VehicleHistoryDialog(v, _svc)) dlg.ShowDialog();
        }
    }

    /// <summary>
    /// VehicleEditDialog - Thêm/sửa phương tiện.
    /// </summary>
    public partial class VehicleEditDialog : Form
    {
        private readonly Vehicle _veh;
        private readonly VehicleService _svc;
        private readonly CustomerService _cusSvc;

        private GTextBox _txtPlate, _txtVIN, _txtEngine, _txtChassis, _txtColor;
        private ComboBox _cboCustomer, _cboBrand, _cboModel, _cboFuel, _cboGear;
        private GTextBox _txtYear, _txtMileage;

        public VehicleEditDialog(Vehicle veh, VehicleService svc, CustomerService cusSvc)
        {
            _veh = veh;
            _svc = svc;
            _cusSvc = cusSvc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Phương tiện";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(540, 560);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtPlate = AddText("Biển số (*)", y);
            _txtVIN = AddText("Số VIN", y + 55);
            _txtEngine = AddText("Số máy", y + 110);
            _txtChassis = AddText("Số khung", y + 165);

            _cboCustomer = AddCombo("Chủ xe (*)", y + 220, 240);
            _cboBrand = AddCombo("Hãng xe", y + 265, 120);
            _cboModel = AddCombo("Dòng xe", y + 310, 130);
            _cboFuel = AddCombo("Nhiên liệu", y + 355, 110);
            _cboGear = AddCombo("Hộp số", y + 355 + 45, 110);

            _txtColor = AddText("Màu", y + 445);
            _txtYear = new GTextBox { PlaceholderText = "Năm SX", Width = 90, Font = new Font("Segoe UI", 11) };
            _txtYear.Location = new Point(300, y + 445);
            _txtMileage = new GTextBox { PlaceholderText = "Số KM", Width = 110, Font = new Font("Segoe UI", 11) };
            _txtMileage.Location = new Point(395, y + 445);

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(390, y + 485);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtYear, _txtMileage, btnSave });
        }

        private GTextBox AddText(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 380, Font = new Font("Segoe UI", 11) };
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

        private void LoadValues()
        {
            _cboCustomer.Items.Add(new Item(-1, "(Chọn khách hàng)"));
            foreach (var c in _cusSvc.Search()) _cboCustomer.Items.Add(new Item(c.Id, c.FullName + " - " + c.Phone));
            _cboCustomer.DisplayMember = "Text";

            if (SessionContext.IsCustomer)
            {
                _cboCustomer.Enabled = false;
                _cboCustomer.Items.Clear();
                foreach (var c in _cusSvc.Search())
                    if (c.Id == (SessionContext.CurrentCustomerId ?? -1))
                        _cboCustomer.Items.Add(new Item(c.Id, c.FullName + " - " + c.Phone));
                _cboCustomer.DisplayMember = "Text";
                if (_cboCustomer.Items.Count > 0) _cboCustomer.SelectedIndex = 0;
            }

            _cboBrand.Items.Add(new Item(-1, "(Tất cả)"));
            foreach (var b in _svc.GetBrands()) _cboBrand.Items.Add(new Item(b.Id, b.Name));
            _cboBrand.DisplayMember = "Text";
            _cboBrand.SelectedIndexChanged += (s, e) => ReloadModels();

            _cboFuel.Items.AddRange(new[] { "", "Xăng", "Dầu", "Hybrid", "Điện" });
            _cboGear.Items.AddRange(new[] { "", "Số sàn", "Số tự động" });

            if (_veh == null)
            {
                _cboCustomer.SelectedIndex = 0;
                _cboBrand.SelectedIndex = 0;
                _cboFuel.SelectedIndex = 0;
                _cboGear.SelectedIndex = 0;
                return;
            }

            _txtPlate.Text = _veh.PlateNumber;
            _txtVIN.Text = _veh.VIN;
            _txtEngine.Text = _veh.EngineNumber;
            _txtChassis.Text = _veh.ChassisNumber;
            _txtColor.Text = _veh.Color;
            _txtYear.Text = _veh.YearManufacture?.ToString();
            _txtMileage.Text = _veh.Mileage.ToString();
            SelectItem(_cboCustomer, _veh.CustomerId);
            SelectItem(_cboBrand, _veh.BrandId ?? -1);
            ReloadModels();
            SelectItem(_cboModel, _veh.ModelId ?? -1);
            _cboFuel.SelectedItem = _veh.FuelType;
            _cboGear.SelectedItem = _veh.Gearbox;
        }

        private void ReloadModels()
        {
            int brandId = (_cboBrand.SelectedItem as Item)?.Id ?? -1;
            _cboModel.Items.Clear();
            _cboModel.Items.Add(new Item(-1, "(Chọn dòng xe)"));
            foreach (var m in _svc.GetModels(brandId > 0 ? (int?)brandId : null))
                _cboModel.Items.Add(new Item(m.Id, m.Name));
            _cboModel.DisplayMember = "Text";
            _cboModel.SelectedIndex = 0;
        }

        private void SelectItem(ComboBox cb, int id)
        {
            for (int i = 0; i < cb.Items.Count; i++)
                if (cb.Items[i] is Item it && it.Id == id) { cb.SelectedIndex = i; return; }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!(_cboCustomer.SelectedItem is Item cust) || cust.Id <= 0)
            {
                FormUtil.ShowWarning("Vui lòng chọn khách hàng.");
                return;
            }

            var v = new Vehicle
            {
                Id = _veh?.Id ?? 0,
                PlateNumber = _txtPlate.Text.Trim().ToUpper(),
                VIN = _txtVIN.Text.Trim().ToUpper(),
                EngineNumber = _txtEngine.Text.Trim().ToUpper(),
                ChassisNumber = _txtChassis.Text.Trim().ToUpper(),
                Color = _txtColor.Text.Trim(),
                CustomerId = cust.Id,
                BrandId = (_cboBrand.SelectedItem as Item)?.Id > 0 ? (int?)((_cboBrand.SelectedItem) as Item).Id : null,
                ModelId = (_cboModel.SelectedItem as Item)?.Id > 0 ? (int?)((_cboModel.SelectedItem) as Item).Id : null,
                FuelType = _cboFuel.SelectedItem?.ToString() ?? "",
                Gearbox = _cboGear.SelectedItem?.ToString() ?? "",
                YearManufacture = int.TryParse(_txtYear.Text, out var yr) ? (int?)yr : null,
                Mileage = int.TryParse(_txtMileage.Text, out var mi) ? mi : 0,
                IsActive = true
            };

            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Save(v);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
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

    /// <summary>
    /// VehicleHistoryDialog - Lịch sử sửa chữa của xe.
    /// </summary>
    public partial class VehicleHistoryDialog : Form
    {
        private readonly Vehicle _veh;
        private readonly VehicleService _svc;
        private DataGridView _grid;

        public VehicleHistoryDialog(Vehicle veh, VehicleService svc)
        {
            _veh = veh;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Lịch sử sửa chữa - " + _veh.PlateNumber;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 480);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card", Padding = new Padding(10) };
            Controls.Add(_grid);
        }

        private void LoadData()
        {
            var rows = _svc.GetServiceHistory(_veh.Id);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Code|Mã phiếu|110",
                "PlateNumber|Biển số|100",
                "Status|Trạng thái|110",
                "CreatedAt|Ngày tạo|140|S",
                "EstimatedCost|Dự toán|120|M",
                "Note|Ghi chú|200");
            _grid.Rows.Clear();
            foreach (var r in rows)
                _grid.Rows.Add(r.Code, r.PlateNumber, r.Status, r.CreatedAt, r.EstimatedCost, r.Note);
        }
    }
}
