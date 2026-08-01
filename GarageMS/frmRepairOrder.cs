using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.Common.UI;
using GarageMS.DTO;
using RepairOrderService = GarageMS.BUS.RepairOrderService;

namespace GarageMS
{
    /// <summary>
    /// frmRepairOrder - Quản lý phiếu sửa chữa: tiếp nhận, dịch vụ, phụ tùng, giao việc, trạng thái.
    /// </summary>
    public partial class frmRepairOrder : Form
    {
        private readonly RepairOrderService _svc = new RepairOrderService();
        private GTextBox _txtSearch;
        private ComboBox _cboStatus;
        private DataGridView _grid;
        private Button _btnAdd, _btnDetail, _btnComplete, _btnCancel;

        public frmRepairOrder()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Phiếu sửa chữa";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ PHIẾU SỬA CHỮA", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã phiếu, khách hàng, biển số...", Width = 300, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData();

            _cboStatus = new ComboBox { Location = new Point(335, 60), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboStatus.Items.Add("(Tất cả trạng thái)");
            _cboStatus.Items.AddRange(new[] { "Tiếp nhận", "Đã chẩn đoán", "Đã báo giá", "Đã duyệt", "Đã giao việc", "Đang sửa", "Hoàn thành", "Đã giao xe", "Đã hủy" });
            _cboStatus.SelectedIndex = 0;
            _cboStatus.SelectedIndexChanged += (s, e) => LoadData();

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnDetail = ThemeManager.CreateButton("Chi tiết", "outline", 100);
            _btnComplete = ThemeManager.CreateButton("Hoàn thành", "success", 120);
            _btnCancel = ThemeManager.CreateButton("Hủy phiếu", "danger", 100);

            var x = 510;
            foreach (var b in new[] { _btnAdd, _btnDetail, _btnComplete, _btnCancel })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => AddNew();
            _btnDetail.Click += (s, e) => OpenDetail(Selected());
            _btnComplete.Click += (s, e) => Complete(Selected());
            _btnCancel.Click += (s, e) => Cancel(Selected());

            _btnAdd.Visible = SessionContext.HasPermission(Perm.RepairCreate);
            _btnComplete.Visible = SessionContext.HasPermission(Perm.RepairComplete);
            _btnCancel.Visible = SessionContext.HasPermission(Perm.RepairCancel);

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenDetail(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_cboStatus);
            Controls.Add(_btnAdd);
            Controls.Add(_btnDetail);
            Controls.Add(_btnComplete);
            Controls.Add(_btnCancel);
        }

        private void LoadData()
        {
            string status = _cboStatus.SelectedIndex <= 0 ? null : RepairOrder.RepairOrderStatus.CodeOf(_cboStatus.SelectedItem.ToString());
            var list = _svc.Search(_txtSearch.Text, status, SessionContext.ScopeCustomerId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã phiếu|100",
                "CustomerName|Khách hàng|180",
                "PlateNumber|Biển số|100",
                "ReceivedDate|Ngày tiếp nhận|130|D",
                "StatusDisplay|Trạng thái|110",
                "IsUrgent|Gấp|50",
                "TotalCost|Tổng chi phí|130|M",
                "AdvisorName|Tiếp nhận viên|130");
            _grid.Rows.Clear();
            foreach (var r in list)
            {
                _grid.Rows.Add(r.Id, r.Code, r.CustomerName, r.PlateNumber, r.ReceivedDate,
                    r.StatusDisplay, r.IsUrgent ? "X" : "", r.TotalCost, r.AdvisorName);
            }
        }

        private RepairOrder Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void AddNew()
        {
            using (var dlg = new RepairOrderEditDialog(_svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void OpenDetail(RepairOrder ro)
        {
            if (ro == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu sửa chữa."); return; }
            using (var dlg = new RepairOrderDetailDialog(ro.Id, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void Complete(RepairOrder ro)
        {
            if (ro == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu sửa chữa."); return; }
            if (ro.Status == RepairOrder.RepairOrderStatus.Cancelled)
            { FormUtil.ShowWarning("Phiếu đã hủy không thể hoàn thành."); return; }
            if (!FormUtil.Confirm("Hoàn thành phiếu \"" + ro.Code + "\"? Hệ thống sẽ xuất kho phụ tùng và tạo hóa đơn.")) return;
            var op = _svc.Complete(ro.Id);
            if (op.Success) { FormUtil.ShowSuccess("Hoàn thành. Hóa đơn mã số " + op.Id + " đã được tạo."); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }

        private void Cancel(RepairOrder ro)
        {
            if (ro == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu sửa chữa."); return; }
            if (!FormUtil.Confirm("Hủy phiếu \"" + ro.Code + "\"?")) return;
            var op = _svc.UpdateStatus(ro.Id, RepairOrder.RepairOrderStatus.Cancelled);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// RepairOrderEditDialog - Tạo mới phiếu tiếp nhận xe.
    /// </summary>
    public partial class RepairOrderEditDialog : Form
    {
        private readonly RepairOrderService _svc;
        private readonly CustomerService _cus = new CustomerService();
        private readonly VehicleService _veh = new VehicleService();
        private readonly EmployeeService _emp = new EmployeeService();

        private ComboBox _cboCustomer, _cboVehicle, _cboAdvisor, _cboFuel;
        private GTextBox _txtOdometer, _txtComplaint, _txtNote;
        private CheckBox _chkUrgent;
        private DateTimePicker _dtpDue;

        public RepairOrderEditDialog(RepairOrderService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadLookups();
        }

        private void InitializeComponent()
        {
            Text = "Tiếp nhận xe";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(560, 620);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _cboCustomer = AddCombo("Khách hàng (*)", y, 460, 220);
            _cboCustomer.SelectedIndexChanged += (s, e) => LoadVehicles();

            _cboVehicle = AddCombo("Xe (*)", y + 55, 460, 180);

            _cboAdvisor = AddCombo("Tiếp nhận viên", y + 110, 460, 220);

            _cboFuel = AddCombo("Mức nhiên liệu", y + 165, 460, 160);
            _cboFuel.Items.AddRange(new[] { "", "Đầy bình", "3/4", "1/2", "1/4", "Cạn bình" });

            _txtOdometer = AddText("Số km đồng hồ", y + 220, false);
            _dtpDue = AddDate("Hẹn trả xe", y + 265);

            _chkUrgent = new CheckBox { Text = "Phiếu gấp", AutoSize = true, Location = new Point(340, y + 250) };

            _txtComplaint = AddMulti("Mô tả tình trạng (*)", y + 320, 100);
            _txtNote = AddMulti("Ghi chú", y + 450, 70);

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(400, y + 545);
            btnSave.Click += BtnSave_Click;

            Controls.Add(_chkUrgent);
            Controls.Add(btnSave);
        }

        private GTextBox AddText(string label, int y, bool readOnly)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 460, Font = new Font("Segoe UI", 11), ReadOnly = readOnly };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private GTextBox AddMulti(string label, int y, int height)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox
            {
                Location = new Point(40, y),
                Width = 460,
                Height = height,
                Multiline = true,
                Font = new Font("Segoe UI", 11)
            };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private ComboBox AddCombo(string label, int y, int width, int dropHeight)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var cb = new ComboBox
            {
                Location = new Point(40, y),
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 11),
                IntegralHeight = false,
                DropDownHeight = dropHeight
            };
            Controls.Add(lbl);
            Controls.Add(cb);
            return cb;
        }

        private DateTimePicker AddDate(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var dtp = new DateTimePicker { Location = new Point(40, y), Width = 460, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(dtp);
            return dtp;
        }

        private void LoadLookups()
        {
            _cboCustomer.Items.Clear();
            _cboCustomer.DisplayMember = "Text";
            foreach (var c in _cus.Search(""))
                _cboCustomer.Items.Add(new ComboItem<Customer>(c, c.FullName + " (" + c.Phone + ")"));

            _cboAdvisor.Items.Clear();
            _cboAdvisor.DisplayMember = "Text";
            foreach (var e in _emp.Search(""))
                _cboAdvisor.Items.Add(new ComboItem<Employee>(e, e.FullName));

            if (_cboCustomer.Items.Count > 0) _cboCustomer.SelectedIndex = 0;
            if (_cboAdvisor.Items.Count > 0) _cboAdvisor.SelectedIndex = 0;
            _cboFuel.SelectedIndex = 0;
            _dtpDue.Value = DateTime.Today.AddDays(1);
        }

        private void LoadVehicles()
        {
            _cboVehicle.Items.Clear();
            _cboVehicle.DisplayMember = "Text";
            var cus = (_cboCustomer.SelectedItem as ComboItem<Customer>)?.Item;
            if (cus == null) return;
            foreach (var v in _veh.GetByCustomer(cus.Id))
                _cboVehicle.Items.Add(new ComboItem<Vehicle>(v, v.PlateNumber + " - " + v.BrandName + " " + v.ModelName));
            if (_cboVehicle.Items.Count > 0) _cboVehicle.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var cus = (_cboCustomer.SelectedItem as ComboItem<Customer>)?.Item;
            var veh = (_cboVehicle.SelectedItem as ComboItem<Vehicle>)?.Item;
            var adv = (_cboAdvisor.SelectedItem as ComboItem<Employee>)?.Item;
            if (cus == null || veh == null) { FormUtil.ShowWarning("Vui lòng chọn khách hàng và xe."); return; }
            if (string.IsNullOrWhiteSpace(_txtComplaint.Text)) { FormUtil.ShowWarning("Vui lòng nhập mô tả tình trạng xe."); return; }

            int? odo = int.TryParse(_txtOdometer.Text, out var o) ? o : (int?)null;
            var ro = new RepairOrder
            {
                CustomerId = cus.Id,
                VehicleId = veh.Id,
                AdvisorId = adv?.Id,
                ReceivedOdometer = odo,
                FuelLevel = _cboFuel.SelectedItem?.ToString(),
                Complaint = _txtComplaint.Text.Trim(),
                IsUrgent = _chkUrgent.Checked,
                Note = _txtNote.Text.Trim(),
                DueDate = _dtpDue.Value
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Create(ro);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowWarning(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }
    }

    /// <summary>
    /// RepairOrderDetailDialog - Xem chi tiết phiếu sửa chữa: dịch vụ, phụ tùng, giao việc, lịch sử.
    /// </summary>
    public partial class RepairOrderDetailDialog : Form
    {
        private readonly int _roId;
        private readonly RepairOrderService _svc;
        private RepairOrder _ro;

        private Label _lblHeader, _lblTotal;
        private TabControl _tabs;
        private DataGridView _gridServices, _gridParts, _gridAssign, _gridHistory;
        private Button _btnAddService, _btnRemoveService, _btnAddPart, _btnRemovePart,
                        _btnAddAssign, _btnProgress, _btnDiagnose, _btnApprove, _btnComplete, _btnCancel, _btnClose;

        public RepairOrderDetailDialog(int roId, RepairOrderService svc)
        {
            _roId = roId;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            Reload();
        }

        private void InitializeComponent()
        {
            Text = "Chi tiết phiếu sửa chữa";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(960, 640);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _lblHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Padding = new Padding(15, 10, 0, 0),
                ForeColor = ThemeManager.Palette.TextColor
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12, 10, 12, 10), Tag = "card" };
            _lblTotal = new Label { Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, Location = new Point(15, 16), ForeColor = ThemeManager.Palette.Danger };

            _btnDiagnose = ThemeManager.CreateButton("Chẩn đoán", "outline", 100, 34);
            _btnApprove = ThemeManager.CreateButton("Duyệt", "success", 90, 34);
            _btnComplete = ThemeManager.CreateButton("Hoàn thành", "success", 110, 34);
            _btnCancel = ThemeManager.CreateButton("Hủy phiếu", "danger", 100, 34);
            _btnClose = ThemeManager.CreateButton("Đóng", "outline", 90, 34);
            _btnClose.Click += (s, e) => Close();

            var bx = 200;
            foreach (var b in new[] { _btnDiagnose, _btnApprove, _btnComplete, _btnCancel, _btnClose })
            {
                b.Location = new Point(bx, 10);
                bx += b.Width + 8;
            }
            _btnDiagnose.Click += (s, e) => Diagnose();
            _btnApprove.Click += (s, e) => Approve();
            _btnComplete.Click += (s, e) => Complete();
            _btnCancel.Click += (s, e) => CancelOrder();

            bottom.Controls.Add(_lblTotal);
            bottom.Controls.Add(_btnDiagnose);
            bottom.Controls.Add(_btnApprove);
            bottom.Controls.Add(_btnComplete);
            bottom.Controls.Add(_btnCancel);
            bottom.Controls.Add(_btnClose);

            _tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 5) };

            // Dịch vụ
            var tabServices = new TabPage("Dịch vụ");
            _gridServices = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var svTop = new Panel { Dock = DockStyle.Top, Height = 46 };
            _btnAddService = ThemeManager.CreateButton("Thêm dịch vụ", "primary", 120, 32);
            _btnRemoveService = ThemeManager.CreateButton("Xóa dịch vụ", "danger", 110, 32);
            _btnAddService.Location = new Point(12, 8);
            _btnRemoveService.Location = new Point(142, 8);
            _btnAddService.Click += (s, e) => AddService();
            _btnRemoveService.Click += (s, e) => RemoveService();
            svTop.Controls.Add(_btnAddService);
            svTop.Controls.Add(_btnRemoveService);
            tabServices.Controls.Add(_gridServices);
            tabServices.Controls.Add(svTop);

            // Phụ tùng
            var tabParts = new TabPage("Phụ tùng");
            _gridParts = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var ptTop = new Panel { Dock = DockStyle.Top, Height = 46 };
            _btnAddPart = ThemeManager.CreateButton("Thêm phụ tùng", "primary", 120, 32);
            _btnRemovePart = ThemeManager.CreateButton("Trả phụ tùng", "danger", 110, 32);
            _btnAddPart.Location = new Point(12, 8);
            _btnRemovePart.Location = new Point(142, 8);
            _btnAddPart.Click += (s, e) => AddPart();
            _btnRemovePart.Click += (s, e) => RemovePart();
            ptTop.Controls.Add(_btnAddPart);
            ptTop.Controls.Add(_btnRemovePart);
            tabParts.Controls.Add(_gridParts);
            tabParts.Controls.Add(ptTop);

            // Giao việc
            var tabAssign = new TabPage("Giao việc");
            _gridAssign = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var asTop = new Panel { Dock = DockStyle.Top, Height = 46 };
            _btnAddAssign = ThemeManager.CreateButton("Giao việc", "primary", 110, 32);
            _btnProgress = ThemeManager.CreateButton("Cập nhật tiến độ", "outline", 150, 32);
            _btnAddAssign.Location = new Point(12, 8);
            _btnProgress.Location = new Point(132, 8);
            _btnAddAssign.Click += (s, e) => AddAssignment();
            _btnProgress.Click += (s, e) => UpdateProgress();
            asTop.Controls.Add(_btnAddAssign);
            asTop.Controls.Add(_btnProgress);
            tabAssign.Controls.Add(_gridAssign);
            tabAssign.Controls.Add(asTop);

            // Lịch sử
            var tabHistory = new TabPage("Lịch sử");
            _gridHistory = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            tabHistory.Controls.Add(_gridHistory);

            _tabs.TabPages.Add(tabServices);
            _tabs.TabPages.Add(tabParts);
            _tabs.TabPages.Add(tabAssign);
            _tabs.TabPages.Add(tabHistory);

            // Khách hàng chỉ xem được chi tiết, không thao tác
            if (SessionContext.IsCustomer)
            {
                _btnDiagnose.Visible = false;
                _btnApprove.Visible = false;
                _btnComplete.Visible = false;
                _btnCancel.Visible = false;
                _btnAddService.Visible = false;
                _btnRemoveService.Visible = false;
                _btnAddPart.Visible = false;
                _btnRemovePart.Visible = false;
                _btnAddAssign.Visible = false;
                _btnProgress.Visible = false;
            }

            Controls.Add(_tabs);
            Controls.Add(bottom);
            Controls.Add(_lblHeader);
        }

        private void Reload()
        {
            _ro = _svc.GetById(_roId);
            if (_ro == null) { FormUtil.ShowError("Không tìm thấy phiếu sửa chữa."); Close(); return; }
            _lblHeader.Text = _ro.Code + " - " + _ro.CustomerName + " | " + _ro.PlateNumber +
                              " | " + _ro.StatusDisplay + " | Ngày tiếp nhận: " + FormUtil.FormatDate(_ro.ReceivedDate);
            _lblTotal.Text = "Tổng chi phí: " + FormUtil.FormatVnd(_ro.TotalCost);
            LoadServices();
            LoadParts();
            LoadAssignments();
            LoadHistory();
        }

        private void LoadServices()
        {
            var list = _svc.GetServices(_roId);
            _gridServices.Columns.Clear();
            FormUtil.SetupGrid(_gridServices,
                "Id|ID|50|H",
                "ServiceCode|Mã DV|80",
                "ServiceName|Tên dịch vụ|220",
                "Quantity|SL|60",
                "Price|Đơn giá|110|M",
                "Discount|Giảm|90|M",
                "Amount|Thành tiền|120|M",
                "TechnicianName|Kỹ thuật viên|140",
                "Status|Trạng thái|90");
            _gridServices.Rows.Clear();
            foreach (var s in list)
                _gridServices.Rows.Add(s.Id, s.ServiceCode, s.ServiceName, s.Quantity, s.Price, s.Discount, s.Amount, s.TechnicianName, s.Status);
        }

        private void LoadParts()
        {
            var list = _svc.GetParts(_roId);
            _gridParts.Columns.Clear();
            FormUtil.SetupGrid(_gridParts,
                "Id|ID|50|H",
                "PartCode|Mã PT|90",
                "PartName|Tên phụ tùng|220",
                "Quantity|SL|60",
                "CostPrice|Giá vốn|100|M",
                "SalePrice|Giá bán|100|M",
                "Discount|Giảm|90|M",
                "Amount|Thành tiền|120|M",
                "StockAvailable|Tồn kho|80|N2",
                "WarehouseName|Kho|90",
                "Status|Trạng thái|90");
            _gridParts.Rows.Clear();
            foreach (var p in list)
                _gridParts.Rows.Add(p.Id, p.PartCode, p.PartName, p.Quantity, p.CostPrice, p.SalePrice, p.Discount, p.Amount, p.StockAvailable, p.WarehouseName, p.Status);
        }

        private void LoadAssignments()
        {
            var list = _svc.GetAssignments(_roId);
            _gridAssign.Columns.Clear();
            FormUtil.SetupGrid(_gridAssign,
                "Id|ID|50|H",
                "TechnicianName|Kỹ thuật viên|160",
                "ServiceName|Dịch vụ|150",
                "TaskName|Nhiệm vụ|200",
                "StatusDisplay|Trạng thái|110",
                "ProgressPercent|Tiến độ %|90",
                "StartDate|Bắt đầu|120|S",
                "DueDate|Hạn|110|S",
                "Note|Ghi chú|150");
            _gridAssign.Rows.Clear();
            foreach (var a in list)
                _gridAssign.Rows.Add(a.Id, a.TechnicianName, a.ServiceName, a.TaskName, a.StatusDisplay, a.ProgressPercent, a.StartDate, a.DueDate, a.Note);
        }

        private void LoadHistory()
        {
            var list = _svc.GetStatusHistory(_roId);
            _gridHistory.Columns.Clear();
            FormUtil.SetupGrid(_gridHistory,
                "FromStatusDisplay|Từ trạng thái|120",
                "ToStatusDisplay|Đến trạng thái|120",
                "ChangedByName|Người thực hiện|150",
                "ChangedAt|Thời gian|140|D",
                "Note|Ghi chú|220");
            _gridHistory.Rows.Clear();
            foreach (var h in list)
                _gridHistory.Rows.Add(h.FromStatusDisplay, h.ToStatusDisplay, h.ChangedByName, h.ChangedAt, h.Note);
        }

        private void AddService()
        {
            using (var dlg = new AddServiceDialog(_svc, _roId))
                if (dlg.ShowDialog() == DialogResult.OK) { LoadServices(); ReloadTotals(); }
        }

        private void RemoveService()
        {
            if (_gridServices.CurrentRow == null || _gridServices.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn dịch vụ."); return; }
            var id = Convert.ToInt32(_gridServices.CurrentRow.Cells[0].Value);
            if (!FormUtil.Confirm("Xóa dịch vụ đã chọn?")) return;
            var op = _svc.RemoveService(id);
            if (op.Success) { LoadServices(); ReloadTotals(); }
            else FormUtil.ShowError(op.Message);
        }

        private void AddPart()
        {
            using (var dlg = new AddPartDialog(_svc, _roId))
                if (dlg.ShowDialog() == DialogResult.OK) { LoadParts(); ReloadTotals(); }
        }

        private void RemovePart()
        {
            if (_gridParts.CurrentRow == null || _gridParts.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng."); return; }
            var id = Convert.ToInt32(_gridParts.CurrentRow.Cells[0].Value);
            if (!FormUtil.Confirm("Trả phụ tùng đã chọn (không tính vào phiếu)?")) return;
            var op = _svc.RemovePart(id);
            if (op.Success) { LoadParts(); ReloadTotals(); }
            else FormUtil.ShowError(op.Message);
        }

        private void AddAssignment()
        {
            using (var dlg = new AssignmentDialog(_svc, _roId))
                if (dlg.ShowDialog() == DialogResult.OK) LoadAssignments();
        }

        private void UpdateProgress()
        {
            if (_gridAssign.CurrentRow == null || _gridAssign.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn nhiệm vụ."); return; }
            var id = Convert.ToInt32(_gridAssign.CurrentRow.Cells[0].Value);
            using (var dlg = new ProgressDialog())
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var op = _svc.UpdateAssignmentProgress(id, dlg.Percent, dlg.Status);
                if (op.Success) LoadAssignments();
                else FormUtil.ShowError(op.Message);
            }
        }

        private void Diagnose()
        {
            using (var dlg = new DiagnoseDialog())
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var op = _svc.Diagnose(_roId, dlg.Diagnosis, dlg.EstimatedCost);
                if (!op.Success) { FormUtil.ShowError(op.Message); return; }
                var st = _svc.UpdateStatus(_roId, RepairOrder.RepairOrderStatus.Diagnosed, "Chẩn đoán xong");
                if (st.Success) { FormUtil.ShowSuccess("Đã lưu chẩn đoán."); Reload(); }
                else FormUtil.ShowError(st.Message);
            }
        }

        private void Approve()
        {
            var op = _svc.UpdateStatus(_roId, RepairOrder.RepairOrderStatus.Approved, "Duyệt báo giá");
            if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
            else FormUtil.ShowError(op.Message);
        }

        private void Complete()
        {
            if (!FormUtil.Confirm("Hoàn thành phiếu? Hệ thống sẽ xuất kho phụ tùng và tạo hóa đơn.")) return;
            var op = _svc.Complete(_roId);
            if (op.Success) { FormUtil.ShowSuccess("Hoàn thành. Hóa đơn mã số " + op.Id + " đã được tạo."); Reload(); }
            else FormUtil.ShowError(op.Message);
        }

        private void CancelOrder()
        {
            if (!FormUtil.Confirm("Hủy phiếu sửa chữa này?")) return;
            var op = _svc.UpdateStatus(_roId, RepairOrder.RepairOrderStatus.Cancelled);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
            else FormUtil.ShowError(op.Message);
        }

        private void ReloadTotals()
        {
            _ro = _svc.GetById(_roId);
            _lblTotal.Text = "Tổng chi phí: " + FormUtil.FormatVnd(_ro.TotalCost);
        }
    }

    /// <summary>
    /// AddServiceDialog - Thêm dịch vụ vào phiếu sửa chữa.
    /// </summary>
    public partial class AddServiceDialog : Form
    {
        private readonly RepairOrderService _svc;
        private readonly int _roId;
        private ComboBox _cboService;
        private GTextBox _txtQty, _txtPrice, _txtDiscount;

        public AddServiceDialog(RepairOrderService svc, int roId)
        {
            _svc = svc;
            _roId = roId;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadServices();
        }

        private void InitializeComponent()
        {
            Text = "Thêm dịch vụ";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(480, 260);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboService = new ComboBox { Location = new Point(40, 40), Width = 400, DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false, DropDownHeight = 220, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            _cboService.SelectedIndexChanged += (s, e) => AutofillPrice();
            var lbl1 = new Label { Text = "Dịch vụ (*)", Location = new Point(40, 20), AutoSize = true };

            _txtQty = new GTextBox { Location = new Point(40, 100), Width = 100, Text = "1", Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Số lượng", Location = new Point(40, 80), AutoSize = true };

            _txtPrice = new GTextBox { Location = new Point(160, 100), Width = 140, Font = new Font("Segoe UI", 11) };
            var lbl3 = new Label { Text = "Đơn giá", Location = new Point(160, 80), AutoSize = true };

            _txtDiscount = new GTextBox { Location = new Point(320, 100), Width = 120, Text = "0", Font = new Font("Segoe UI", 11) };
            var lbl4 = new Label { Text = "Giảm giá (VNĐ)", Location = new Point(320, 80), AutoSize = true };

            var btnSave = ThemeManager.CreateButton("THÊM", "primary", 110);
            btnSave.Location = new Point(340, 180);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(220, 180);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lbl1, _cboService, lbl2, _txtQty, lbl3, _txtPrice, lbl4, _txtDiscount, btnSave, btnCancel });
        }

        private void LoadServices()
        {
            var svc = new ServiceCatalogService();
            _cboService.Items.Clear();
            foreach (var s in svc.Search(""))
                _cboService.Items.Add(new ComboItem<GarageMS.DTO.Service>(s, s.Name + " (" + FormUtil.FormatVnd(s.Price) + ")"));
            if (_cboService.Items.Count > 0) _cboService.SelectedIndex = 0;
        }

        private void AutofillPrice()
        {
            var s = (_cboService.SelectedItem as ComboItem<GarageMS.DTO.Service>)?.Item;
            if (s != null) _txtPrice.Text = s.Price.ToString("0");
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var s = (_cboService.SelectedItem as ComboItem<GarageMS.DTO.Service>)?.Item;
            if (s == null) { FormUtil.ShowWarning("Vui lòng chọn dịch vụ."); return; }
            if (!int.TryParse(_txtQty.Text, out var qty) || qty <= 0) { FormUtil.ShowWarning("Số lượng không hợp lệ."); return; }
            if (!decimal.TryParse(_txtPrice.Text, out var price) || price < 0) { FormUtil.ShowWarning("Đơn giá không hợp lệ."); return; }
            decimal.TryParse(_txtDiscount.Text, out var disc);

            var op = _svc.AddService(_roId, s.Id, qty, price, disc);
            if (op.Success) { DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// AddPartDialog - Thêm phụ tùng vào phiếu sửa chữa.
    /// </summary>
    public partial class AddPartDialog : Form
    {
        private readonly RepairOrderService _svc;
        private readonly int _roId;
        private ComboBox _cboPart, _cboWarehouse;
        private GTextBox _txtQty, _txtCost, _txtSale, _txtDiscount;

        public AddPartDialog(RepairOrderService svc, int roId)
        {
            _svc = svc;
            _roId = roId;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Thêm phụ tùng";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(500, 330);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboPart = new ComboBox { Location = new Point(40, 40), Width = 420, DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false, DropDownHeight = 220, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            _cboPart.SelectedIndexChanged += (s, e) => AutofillPrice();
            var lbl1 = new Label { Text = "Phụ tùng (chỉ hiện hàng tồn)", Location = new Point(40, 20), AutoSize = true };

            _cboWarehouse = new ComboBox { Location = new Point(40, 100), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lblW = new Label { Text = "Kho xuất", Location = new Point(40, 80), AutoSize = true };

            _txtQty = new GTextBox { Location = new Point(260, 100), Width = 100, Text = "1", Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Số lượng", Location = new Point(260, 80), AutoSize = true };

            _txtCost = new GTextBox { Location = new Point(40, 170), Width = 130, Font = new Font("Segoe UI", 11) };
            var lbl3 = new Label { Text = "Giá vốn", Location = new Point(40, 150), AutoSize = true };

            _txtSale = new GTextBox { Location = new Point(190, 170), Width = 130, Font = new Font("Segoe UI", 11) };
            var lbl4 = new Label { Text = "Giá bán", Location = new Point(190, 150), AutoSize = true };

            _txtDiscount = new GTextBox { Location = new Point(340, 170), Width = 120, Text = "0", Font = new Font("Segoe UI", 11) };
            var lbl5 = new Label { Text = "Giảm giá", Location = new Point(340, 150), AutoSize = true };

            var btnSave = ThemeManager.CreateButton("THÊM", "primary", 110);
            btnSave.Location = new Point(360, 240);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(240, 240);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lbl1, _cboPart, lblW, _cboWarehouse, lbl2, _txtQty, lbl3, _txtCost, lbl4, _txtSale, lbl5, _txtDiscount, btnSave, btnCancel });
        }

        private void LoadData()
        {
            var partSvc = new PartService();
            _cboPart.Items.Clear();
            foreach (var p in partSvc.Search(null, true))
                _cboPart.Items.Add(new ComboItem<Part>(p, p.Code + " - " + p.Name + " (tồn: " + p.StockOnHand + ")"));
            if (_cboPart.Items.Count > 0) _cboPart.SelectedIndex = 0;

            var whSvc = new WarehouseService();
            _cboWarehouse.Items.Clear();
            foreach (var w in whSvc.GetWarehouses())
                _cboWarehouse.Items.Add(new ComboItem<Warehouse>(w, w.Name));
            if (_cboWarehouse.Items.Count > 0) _cboWarehouse.SelectedIndex = 0;
        }

        private void AutofillPrice()
        {
            var p = (_cboPart.SelectedItem as ComboItem<Part>)?.Item;
            if (p == null) return;
            _txtCost.Text = p.CostPrice.ToString("0");
            _txtSale.Text = p.SalePrice.ToString("0");
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var p = (_cboPart.SelectedItem as ComboItem<Part>)?.Item;
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng."); return; }
            if (!decimal.TryParse(_txtQty.Text, out var qty) || qty <= 0) { FormUtil.ShowWarning("Số lượng không hợp lệ."); return; }
            if (!decimal.TryParse(_txtCost.Text, out var cost) || cost < 0) { FormUtil.ShowWarning("Giá vốn không hợp lệ."); return; }
            if (!decimal.TryParse(_txtSale.Text, out var sale) || sale < 0) { FormUtil.ShowWarning("Giá bán không hợp lệ."); return; }
            decimal.TryParse(_txtDiscount.Text, out var disc);
            var wh = (_cboWarehouse.SelectedItem as ComboItem<Warehouse>)?.Item;

            var op = _svc.AddPart(_roId, p.Id, qty, cost, sale, disc, wh?.Id);
            if (op.Success) { DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// AssignmentDialog - Giao việc cho kỹ thuật viên.
    /// </summary>
    public partial class AssignmentDialog : Form
    {
        private readonly RepairOrderService _svc;
        private readonly int _roId;
        private ComboBox _cboTech;
        private GTextBox _txtTask, _txtDesc;
        private DateTimePicker _dtpDue;

        public AssignmentDialog(RepairOrderService svc, int roId)
        {
            _svc = svc;
            _roId = roId;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadTechs();
        }

        private void InitializeComponent()
        {
            Text = "Giao việc";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 300);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _cboTech = new ComboBox { Location = new Point(40, 40), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lbl1 = new Label { Text = "Kỹ thuật viên (*)", Location = new Point(40, 20), AutoSize = true };

            _txtTask = new GTextBox { PlaceholderText = "Nhiệm vụ", Location = new Point(40, 90), Width = 380, Font = new Font("Segoe UI", 11) };
            _txtDesc = new GTextBox { PlaceholderText = "Mô tả", Location = new Point(40, 140), Width = 380, Font = new Font("Segoe UI", 11) };
            _dtpDue = new DateTimePicker { Location = new Point(40, 190), Width = 380, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("GIAO", "primary", 110);
            btnSave.Location = new Point(320, 240);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(210, 240);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lbl1, _cboTech, _txtTask, _txtDesc, _dtpDue, btnSave, btnCancel });
        }

        private void LoadTechs()
        {
            _cboTech.Items.Clear();
            foreach (var e in _svc.GetTechnicians())
                _cboTech.Items.Add(new ComboItem<Employee>(e, e.FullName + " (" + e.PositionName + ")"));
            if (_cboTech.Items.Count > 0) _cboTech.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var tech = (_cboTech.SelectedItem as ComboItem<Employee>)?.Item;
            if (tech == null) { FormUtil.ShowWarning("Vui lòng chọn kỹ thuật viên."); return; }
            var a = new Assignment
            {
                RepairOrderId = _roId,
                TechnicianId = tech.Id,
                TaskName = _txtTask.Text.Trim(),
                Description = _txtDesc.Text.Trim(),
                DueDate = _dtpDue.Value
            };
            var op = _svc.CreateAssignment(a);
            if (op.Success) { DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// DiagnoseDialog - Nhập kết quả chẩn đoán và chi phí dự kiến.
    /// </summary>
    public partial class DiagnoseDialog : Form
    {
        public string Diagnosis;
        public decimal EstimatedCost;
        private GTextBox _txtDiag, _txtCost;

        public DiagnoseDialog()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Chẩn đoán & báo giá";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 260);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _txtDiag = new GTextBox { PlaceholderText = "Kết quả chẩn đoán (*)", Location = new Point(40, 40), Width = 380, Height = 70, Multiline = true, Font = new Font("Segoe UI", 11) };
            _txtCost = new GTextBox { PlaceholderText = "Chi phí dự kiến", Location = new Point(40, 130), Width = 200, Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(320, 180);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(210, 180);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { _txtDiag, _txtCost, btnSave, btnCancel });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtDiag.Text)) { FormUtil.ShowWarning("Vui lòng nhập kết quả chẩn đoán."); return; }
            decimal.TryParse(_txtCost.Text, out var cost);
            Diagnosis = _txtDiag.Text.Trim();
            EstimatedCost = cost;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// ProgressDialog - Cập nhật tiến độ giao việc.
    /// </summary>
    public partial class ProgressDialog : Form
    {
        public int Percent;
        public string Status;
        private ComboBox _cboStatus;
        private GTextBox _txtPercent;

        public ProgressDialog()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Cập nhật tiến độ";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(360, 180);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _txtPercent = new GTextBox { PlaceholderText = "Tiến độ % (0-100)", Location = new Point(40, 40), Width = 280, Font = new Font("Segoe UI", 11) };
            _cboStatus = new ComboBox { Location = new Point(40, 90), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            _cboStatus.Items.AddRange(new[] { "ASSIGNED", "IN_PROGRESS", "BLOCKED", "COMPLETED" });
            _cboStatus.SelectedIndex = 1;

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(220, 130);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtPercent, _cboStatus, btnSave });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(_txtPercent.Text, out var p) || p < 0 || p > 100) { FormUtil.ShowWarning("Tiến độ phải từ 0 đến 100."); return; }
            Percent = p;
            Status = _cboStatus.SelectedItem?.ToString();
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// ComboItem - Hộp combo hiển thị nhãn văn bản gắn với đối tượng DTO.
    /// </summary>
    public class ComboItem<T>
    {
        public T Item { get; }
        public string Text { get; }

        public ComboItem(T item, string text) { Item = item; Text = text; }
        public override string ToString() => Text;
    }
}
