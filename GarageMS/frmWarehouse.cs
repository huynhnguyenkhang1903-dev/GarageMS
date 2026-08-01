using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmWarehouse - Quản lý kho: kho, phiếu nhập, phiếu xuất, kiểm kho, điều chỉnh, nhật ký.
    /// </summary>
    public partial class frmWarehouse : Form
    {
        private readonly WarehouseService _svc = new WarehouseService();
        private TabControl _tabs;

        public frmWarehouse()
        {
            InitializeComponent();
            BuildTabs();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Kho & tồn kho";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void BuildTabs()
        {
            _tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) };
            _tabs.TabPages.Add(BuildWarehouseTab());
            _tabs.TabPages.Add(BuildStockInTab());
            _tabs.TabPages.Add(BuildStockOutTab());
            _tabs.TabPages.Add(BuildCountTab());
            _tabs.TabPages.Add(BuildAdjustTab());
            _tabs.TabPages.Add(BuildLogTab());
            Controls.Add(_tabs);
        }

        // ==================== TAB 1: KHO ====================

        private TabPage BuildWarehouseTab()
        {
            var page = new TabPage("Danh mục kho") { Padding = new Padding(10) };

            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnAdd = ThemeManager.CreateButton("Thêm kho", "primary", 110);
            var btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            var btnDel = ThemeManager.CreateButton("Xóa", "danger", 90);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel });

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "Id|ID|50|H", "Code|Mã kho|90", "Name|Tên kho|200", "Address|Địa chỉ|260", "IsActive|Hoạt động|90");
                grid.Rows.Clear();
                foreach (var w in _svc.GetWarehouses(false))
                    grid.Rows.Add(w.Id, w.Code, w.Name, w.Address, w.IsActive ? "Có" : "Không");
            }

            btnAdd.Click += (s, e) =>
            {
                using (var dlg = new WarehouseEditDialog(null, _svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnEdit.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn kho."); return; }
                using (var dlg = new WarehouseEditDialog(_svc.GetWarehouses(false).Find(w => w.Id == (int)grid.CurrentRow.Cells[0].Value), _svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnDel.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn kho."); return; }
                if (!FormUtil.Confirm("Xóa kho này?")) return;
                // kho không có phiếu nhập/xuất thì xóa được, còn lại chỉ vô hiệu hóa
                var op = _svc.SaveWarehouse(new Warehouse
                {
                    Id = (int)grid.CurrentRow.Cells[0].Value,
                    IsActive = false
                });
                FormUtil.ShowSuccess(op.Success ? "Đã vô hiệu hóa kho." : op.Message);
                Reload();
            };

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }

        // ==================== TAB 2: NHẬP KHO ====================

        private TabPage BuildStockInTab()
        {
            var page = new TabPage("Phiếu nhập kho") { Padding = new Padding(10) };
            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnAdd = ThemeManager.CreateButton("Tạo phiếu nhập", "primary", 130);
            var btnCancel = ThemeManager.CreateButton("Hủy phiếu", "danger", 100);
            var btnView = ThemeManager.CreateButton("Xem chi tiết", "outline", 110);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.AddRange(new Control[] { btnAdd, btnView, btnCancel });

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "Id|ID|50|H", "Code|Mã phiếu|110", "WarehouseName|Kho|140", "SupplierName|Nhà cung cấp|160",
                    "TotalAmount|Tổng tiền|120|M", "Status|Trạng thái|100", "CreatedAt|Ngày|120|D", "CreatedBy|Người lập|110");
                grid.Rows.Clear();
                foreach (var si in _svc.SearchStockIn())
                    grid.Rows.Add(si.Id, si.Code, si.WarehouseName, si.SupplierName, si.TotalAmount,
                        si.Status == "CANCELLED" ? "Đã hủy" : "Hoàn tất", si.CreatedAt, si.CreatedBy);
            }

            btnAdd.Click += (s, e) =>
            {
                using (var dlg = new StockInDialog(_svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnView.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                var id = (int)grid.CurrentRow.Cells[0].Value;
                var items = _svc.GetStockInItems(id);
                var lines = "";
                foreach (var it in items) lines += it.PartName + " x" + it.Quantity + " (" + FormUtil.FormatVnd(it.TotalAmount) + ")\n";
                FormUtil.ShowInfo(lines, "Chi tiết phiếu nhập " + _svc.GetStockIn(id).Code);
            };
            btnCancel.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                if (!FormUtil.Confirm("Hủy phiếu nhập này? Tồn kho sẽ được hoàn trả.")) return;
                var op = _svc.CancelStockIn((int)grid.CurrentRow.Cells[0].Value);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
                else FormUtil.ShowError(op.Message);
            };

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }

        // ==================== TAB 3: XUẤT KHO ====================

        private TabPage BuildStockOutTab()
        {
            var page = new TabPage("Phiếu xuất kho") { Padding = new Padding(10) };
            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnAdd = ThemeManager.CreateButton("Tạo phiếu xuất", "primary", 130);
            var btnCancel = ThemeManager.CreateButton("Hủy phiếu", "danger", 100);
            var btnView = ThemeManager.CreateButton("Xem chi tiết", "outline", 110);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.AddRange(new Control[] { btnAdd, btnView, btnCancel });

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "Id|ID|50|H", "Code|Mã phiếu|110", "WarehouseName|Kho|130", "ReasonDisplay|Lý do|120",
                    "ReferenceCode|Tham chiếu|110", "Status|Trạng thái|90", "CreatedAt|Ngày|120|D", "CreatedBy|Người lập|110");
                grid.Rows.Clear();
                foreach (var so in _svc.SearchStockOut())
                    grid.Rows.Add(so.Id, so.Code, so.WarehouseName, so.ReasonDisplay, so.ReferenceCode,
                        so.Status == "CANCELLED" ? "Đã hủy" : "Hoàn tất", so.CreatedAt, so.CreatedBy);
            }

            btnAdd.Click += (s, e) =>
            {
                using (var dlg = new StockOutDialog(_svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnView.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                var id = (int)grid.CurrentRow.Cells[0].Value;
                var lines = "";
                foreach (var it in _svc.GetStockOutItems(id)) lines += it.PartName + " x" + it.Quantity + " (" + FormUtil.FormatVnd(it.TotalAmount) + ")\n";
                FormUtil.ShowInfo(lines, "Chi tiết phiếu xuất " + _svc.GetStockOut(id).Code);
            };
            btnCancel.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                if (!FormUtil.Confirm("Hủy phiếu xuất này? Tồn kho sẽ được hoàn trả.")) return;
                var op = _svc.CancelStockOut((int)grid.CurrentRow.Cells[0].Value);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
                else FormUtil.ShowError(op.Message);
            };

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }

        // ==================== TAB 4: KIỂM KHO ====================

        private TabPage BuildCountTab()
        {
            var page = new TabPage("Kiểm kho") { Padding = new Padding(10) };
            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnNew = ThemeManager.CreateButton("Tạo phiếu kiểm", "primary", 130);
            var btnOpen = ThemeManager.CreateButton("Thực hiện kiểm", "warning", 120);
            var btnComplete = ThemeManager.CreateButton("Hoàn tất", "success", 100);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.AddRange(new Control[] { btnNew, btnOpen, btnComplete });

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "Id|ID|50|H", "Code|Mã phiếu|110", "WarehouseName|Kho|140", "CountDate|Ngày kiểm|120|S",
                    "Status|Trạng thái|110", "Note|Ghi chú|180");
                grid.Rows.Clear();
                foreach (var ic in _svc.SearchInventoryCounts())
                    grid.Rows.Add(ic.Id, ic.Code, ic.WarehouseName, ic.CountDate, StatusDisplay(ic.Status), ic.Note);
            }

            btnNew.Click += (s, e) =>
            {
                using (var dlg = new CountCreateDialog(_svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnOpen.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                var id = (int)grid.CurrentRow.Cells[0].Value;
                var ic = _svc.GetInventoryCount(id);
                if (ic.Status == "COMPLETED") { FormUtil.ShowInfo("Phiếu này đã hoàn tất."); return; }
                using (var dlg = new CountExecuteDialog(ic, _svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };
            btnComplete.Click += (s, e) =>
            {
                if (grid.CurrentRow == null || grid.CurrentRow.Cells[0].Value == null) { FormUtil.ShowWarning("Vui lòng chọn phiếu."); return; }
                var id = (int)grid.CurrentRow.Cells[0].Value;
                if (!FormUtil.Confirm("Hoàn tất phiếu kiểm này? Tồn kho sẽ được cập nhật theo số liệu thực tế.")) return;
                var op = _svc.CompleteInventoryCount(id);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
                else FormUtil.ShowError(op.Message);
            };

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }

        private static string StatusDisplay(string s)
        {
            switch (s)
            {
                case "IN_PROGRESS": return "Đang kiểm";
                case "COMPLETED": return "Hoàn tất";
                case "CANCELLED": return "Đã hủy";
                default: return s;
            }
        }

        // ==================== TAB 5: ĐIỀU CHỈNH TỒN ====================

        private TabPage BuildAdjustTab()
        {
            var page = new TabPage("Điều chỉnh tồn") { Padding = new Padding(10) };
            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnAdjust = ThemeManager.CreateButton("Điều chỉnh tồn", "warning", 130);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.Add(btnAdjust);

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "Code|Mã phiếu|100", "PartCode|Mã PT|90", "PartName|Phụ tùng|180", "WarehouseName|Kho|120",
                    "OldQuantity|Tồn cũ|80|M", "NewQuantity|Tồn mới|80|M", "Reason|Lý do|140", "CreatedAt|Ngày|120|D", "CreatedBy|Người thực hiện|110");
                grid.Rows.Clear();
                foreach (var a in _svc.GetAdjustments())
                    grid.Rows.Add(a.Code, a.PartCode, a.PartName, a.WarehouseName, a.OldQuantity, a.NewQuantity,
                        a.Reason, a.CreatedAt, a.CreatedBy);
            }

            btnAdjust.Click += (s, e) =>
            {
                using (var dlg = new AdjustDialog(_svc))
                    if (dlg.ShowDialog() == DialogResult.OK) Reload();
            };

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }

        // ==================== TAB 6: NHẬT KÝ KHO ====================

        private TabPage BuildLogTab()
        {
            var page = new TabPage("Nhật ký kho") { Padding = new Padding(10) };
            var grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var btnRefresh = ThemeManager.CreateButton("Làm mới", "outline", 100);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(5, 5, 0, 0) };
            toolbar.Controls.Add(btnRefresh);

            void Reload()
            {
                grid.Columns.Clear();
                FormUtil.SetupGrid(grid,
                    "PartCode|Mã PT|90", "PartName|Phụ tùng|180", "WarehouseName|Kho|120", "ChangeTypeDisplay|Loại|100",
                    "ReferenceCode|Phiếu|110", "QuantityBefore|Trước|80|M", "QuantityChange|+/-|80|M", "QuantityAfter|Sau|80|M",
                    "CreatedAt|Thời gian|120|D", "CreatedBy|Người thực hiện|110");
                grid.Rows.Clear();
                foreach (var l in _svc.GetStockLogs())
                    grid.Rows.Add(l.PartCode, l.PartName, l.WarehouseName, l.ChangeTypeDisplay, l.ReferenceCode,
                        l.QuantityBefore, l.QuantityChange, l.QuantityAfter, l.CreatedAt, l.CreatedBy);
            }

            btnRefresh.Click += (s, e) => Reload();

            page.Controls.Add(grid);
            page.Controls.Add(toolbar);
            Reload();
            return page;
        }
    }

    // ==================== DIALOGS ====================

    /// <summary>WarehouseEditDialog - Thêm/sửa kho.</summary>
    public partial class WarehouseEditDialog : Form
    {
        private readonly Warehouse _w;
        private readonly WarehouseService _svc;
        private GTextBox _txtCode, _txtName, _txtAddress;
        private CheckBox _chkActive;

        public WarehouseEditDialog(Warehouse w, WarehouseService svc)
        {
            _w = w;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            if (_w != null)
            {
                _txtCode.Text = _w.Code;
                _txtCode.ReadOnly = true;
                _txtName.Text = _w.Name;
                _txtAddress.Text = _w.Address;
                _chkActive.Checked = _w.IsActive;
            }
        }

        private void InitializeComponent()
        {
            Text = "Kho";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(420, 280);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lblCode = new Label { Text = "Mã kho", Location = new Point(40, 30), AutoSize = true };
            _txtCode = new GTextBox { Location = new Point(40, 50), Width = 340, Font = new Font("Segoe UI", 11) };
            var lblName = new Label { Text = "Tên kho (*)", Location = new Point(40, 90), AutoSize = true };
            _txtName = new GTextBox { Location = new Point(40, 110), Width = 340, Font = new Font("Segoe UI", 11) };
            var lblAddr = new Label { Text = "Địa chỉ", Location = new Point(40, 150), AutoSize = true };
            _txtAddress = new GTextBox { Location = new Point(40, 170), Width = 340, Font = new Font("Segoe UI", 11) };
            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(40, 210), Checked = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(260, 205);
            btnSave.Click += (s, e) =>
            {
                var op = _svc.SaveWarehouse(new Warehouse
                {
                    Id = _w?.Id ?? 0,
                    Code = _txtCode.Text.Trim(),
                    Name = _txtName.Text.Trim(),
                    Address = _txtAddress.Text.Trim(),
                    IsActive = _chkActive.Checked
                });
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowWarning(op.Message);
            };

            Controls.AddRange(new Control[] { lblCode, _txtCode, lblName, _txtName, lblAddr, _txtAddress, _chkActive, btnSave });
        }
    }

    /// <summary>StockInDialog - Tạo phiếu nhập kho (nhiều dòng phụ tùng).</summary>
    public partial class StockInDialog : Form
    {
        private readonly WarehouseService _svc;
        private readonly PartService _parts = new PartService();
        private readonly SupplierService _suppliers = new SupplierService();
        private ComboBox _cboWarehouse, _cboSupplier, _cboPart;
        private GTextBox _txtQty, _txtPrice, _txtNote;
        private DataGridView _grid;
        private Button _btnAddItem, _btnRemoveItem, _btnSave;
        private readonly List<StockInvoiceItem> _items = new List<StockInvoiceItem>();

        public StockInDialog(WarehouseService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadLookups();
        }

        private void InitializeComponent()
        {
            Text = "Phiếu nhập kho";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(860, 560);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 130, Padding = new Padding(15, 15, 15, 0) };
            _cboWarehouse = MakeCombo(top, 15, 10, "Kho");
            _cboSupplier = MakeCombo(top, 250, 10, "Nhà cung cấp");
            _txtNote = MakeText(top, 15, 55, "Ghi chú");

            var mid = new Panel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(15, 8, 15, 0) };
            _cboPart = MakeCombo(mid, 0, 0, null);
            _cboPart.Width = 380;
            _txtQty = MakeText(mid, 400, 0, "SL");
            _txtQty.Width = 70;
            _txtPrice = MakeText(mid, 485, 0, "Giá vốn");
            _txtPrice.Width = 110;
            _btnAddItem = ThemeManager.CreateButton("Thêm dòng", "primary", 100);
            _btnAddItem.Location = new Point(620, 0);
            _btnAddItem.Click += BtnAddItem_Click;
            mid.Controls.Add(_btnAddItem);

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            FormUtil.SetupGrid(_grid,
                "PartCode|Mã PT|90", "PartName|Phụ tùng|260", "Quantity|SL|70", "CostPrice|Giá vốn|100|M", "TotalAmount|Thành tiền|110|M");

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 55, Padding = new Padding(15, 10, 15, 0) };
            _btnRemoveItem = ThemeManager.CreateButton("Xóa dòng", "danger", 100);
            _btnRemoveItem.Location = new Point(0, 0);
            _btnRemoveItem.Click += (s, e) => { if (_grid.CurrentRow != null) { _items.RemoveAt(_grid.CurrentRow.Index); RefreshGrid(); } };
            _btnSave = ThemeManager.CreateButton("LƯU PHIẾU NHẬP", "success", 150);
            _btnSave.Dock = DockStyle.Right;
            _btnSave.Click += BtnSave_Click;
            bottom.Controls.Add(_btnRemoveItem);
            bottom.Controls.Add(_btnSave);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(mid);
            Controls.Add(top);
        }

        private ComboBox MakeCombo(Control parent, int x, int y, string label)
        {
            if (label != null)
            {
                var lbl = new Label { Text = label, Location = new Point(x, y - 2), AutoSize = true, ForeColor = ThemeManager.Palette.TextMuted };
                parent.Controls.Add(lbl);
            }
            var cb = new ComboBox { Location = new Point(x, y + 18), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            parent.Controls.Add(cb);
            return cb;
        }

        private GTextBox MakeText(Control parent, int x, int y, string placeholder)
        {
            if (placeholder != null)
            {
                var lbl = new Label { Text = placeholder, Location = new Point(x, y - 2), AutoSize = true, ForeColor = ThemeManager.Palette.TextMuted };
                parent.Controls.Add(lbl);
            }
            var tb = new GTextBox { Location = new Point(x, y + 18), Width = 220, Font = new Font("Segoe UI", 10), PlaceholderText = placeholder ?? "" };
            parent.Controls.Add(tb);
            return tb;
        }

        private void LoadLookups()
        {
            foreach (var w in _svc.GetWarehouses()) _cboWarehouse.Items.Add(new Item(w.Id, w.Name));
            _cboWarehouse.DisplayMember = "Text";
            foreach (var s in _suppliers.Search()) _cboSupplier.Items.Add(new Item(s.Id, s.Name));
            _cboSupplier.DisplayMember = "Text";
            foreach (var p in _parts.Search()) _cboPart.Items.Add(new Item(p.Id, p.Code + " - " + p.Name));
            _cboPart.DisplayMember = "Text";
            if (_cboWarehouse.Items.Count > 0) _cboWarehouse.SelectedIndex = 0;
            if (_cboSupplier.Items.Count > 0) _cboSupplier.SelectedIndex = 0;
            if (_cboPart.Items.Count > 0) _cboPart.SelectedIndex = 0;
        }

        private void BtnAddItem_Click(object sender, EventArgs e)
        {
            if (!(_cboPart.SelectedItem is Item it) || it.Id <= 0) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng."); return; }
            if (!decimal.TryParse(_txtQty.Text, out var qty) || qty <= 0) { FormUtil.ShowWarning("Vui lòng nhập số lượng."); return; }
            if (!decimal.TryParse(_txtPrice.Text, out var price) || price < 0) { FormUtil.ShowWarning("Vui lòng nhập giá vốn."); return; }

            foreach (var ex in _items)
                if (ex.PartId == it.Id) { ex.Quantity += qty; ex.CostPrice = price; RefreshGrid(); return; }

            _items.Add(new StockInvoiceItem { PartId = it.Id, PartCode = it.Text.Split(' ')[0], PartName = it.Text.Split('-')[1].Trim(), Quantity = qty, CostPrice = price });
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            _grid.Rows.Clear();
            foreach (var it in _items) _grid.Rows.Add(it.PartCode, it.PartName, it.Quantity, it.CostPrice, it.TotalAmount);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!(_cboWarehouse.SelectedItem is Item w) || w.Id <= 0) { FormUtil.ShowWarning("Vui lòng chọn kho."); return; }
            if (_items.Count == 0) { FormUtil.ShowWarning("Chưa có dòng phụ tùng nào."); return; }
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.CreateStockIn(w.Id,
                    (_cboSupplier.SelectedItem as Item)?.Id > 0 ? (int?)((_cboSupplier.SelectedItem) as Item).Id : null,
                    _txtNote.Text.Trim(), _items);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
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

    /// <summary>StockOutDialog - Tạo phiếu xuất kho.</summary>
    public partial class StockOutDialog : Form
    {
        private readonly WarehouseService _svc;
        private readonly PartService _parts = new PartService();
        private readonly EmployeeService _emps = new EmployeeService();
        private ComboBox _cboWarehouse, _cboEmployee, _cboPart, _cboReason;
        private GTextBox _txtQty, _txtPrice, _txtRef, _txtNote;
        private DataGridView _grid;
        private Button _btnAddItem, _btnRemoveItem, _btnSave;
        private readonly List<StockOutInvoiceItem> _items = new List<StockOutInvoiceItem>();

        public StockOutDialog(WarehouseService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadLookups();
        }

        private void InitializeComponent()
        {
            Text = "Phiếu xuất kho";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(880, 580);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 130, Padding = new Padding(15, 15, 15, 0) };
            _cboWarehouse = MakeCombo(top, 15, 10, "Kho");
            _cboReason = MakeCombo(top, 250, 10, "Lý do xuất");
            _cboEmployee = MakeCombo(top, 485, 10, "Người nhận");
            _txtRef = MakeText(top, 15, 55, "Số tham chiếu (VD: PSC...)");
            _txtNote = MakeText(top, 250, 55, "Ghi chú");

            var mid = new Panel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(15, 8, 15, 0) };
            _cboPart = MakeCombo(mid, 0, 0, null);
            _cboPart.Width = 380;
            _txtQty = MakeText(mid, 400, 0, "SL");
            _txtQty.Width = 70;
            _txtPrice = MakeText(mid, 485, 0, "Giá bán");
            _txtPrice.Width = 110;
            _btnAddItem = ThemeManager.CreateButton("Thêm dòng", "primary", 100);
            _btnAddItem.Location = new Point(620, 0);
            _btnAddItem.Click += BtnAddItem_Click;
            mid.Controls.Add(_btnAddItem);

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            FormUtil.SetupGrid(_grid,
                "PartCode|Mã PT|90", "PartName|Phụ tùng|260", "Quantity|SL|70", "SalePrice|Giá bán|100|M", "TotalAmount|Thành tiền|110|M");

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 55, Padding = new Padding(15, 10, 15, 0) };
            _btnRemoveItem = ThemeManager.CreateButton("Xóa dòng", "danger", 100);
            _btnRemoveItem.Location = new Point(0, 0);
            _btnRemoveItem.Click += (s, e) => { if (_grid.CurrentRow != null) { _items.RemoveAt(_grid.CurrentRow.Index); RefreshGrid(); } };
            _btnSave = ThemeManager.CreateButton("LƯU PHIẾU XUẤT", "success", 150);
            _btnSave.Dock = DockStyle.Right;
            _btnSave.Click += BtnSave_Click;
            bottom.Controls.Add(_btnRemoveItem);
            bottom.Controls.Add(_btnSave);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(mid);
            Controls.Add(top);
        }

        private ComboBox MakeCombo(Control parent, int x, int y, string label)
        {
            if (label != null)
            {
                var lbl = new Label { Text = label, Location = new Point(x, y - 2), AutoSize = true, ForeColor = ThemeManager.Palette.TextMuted };
                parent.Controls.Add(lbl);
            }
            var cb = new ComboBox { Location = new Point(x, y + 18), Width = 215, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            parent.Controls.Add(cb);
            return cb;
        }

        private GTextBox MakeText(Control parent, int x, int y, string placeholder)
        {
            if (placeholder != null)
            {
                var lbl = new Label { Text = placeholder, Location = new Point(x, y - 2), AutoSize = true, ForeColor = ThemeManager.Palette.TextMuted };
                parent.Controls.Add(lbl);
            }
            var tb = new GTextBox { Location = new Point(x, y + 18), Width = 215, Font = new Font("Segoe UI", 10), PlaceholderText = placeholder ?? "" };
            parent.Controls.Add(tb);
            return tb;
        }

        private void LoadLookups()
        {
            foreach (var w in _svc.GetWarehouses()) _cboWarehouse.Items.Add(new Item(w.Id, w.Name));
            _cboWarehouse.DisplayMember = "Text";

            _cboReason.Items.Add(new ReasonItem("REPAIR", "Xuất sửa chữa"));
            _cboReason.Items.Add(new ReasonItem("SALE", "Bán hàng"));
            _cboReason.Items.Add(new ReasonItem("RETURN_SUPPLIER", "Trả nhà cung cấp"));
            _cboReason.Items.Add(new ReasonItem("WASTE", "Thanh lý / Hỏng"));
            _cboReason.Items.Add(new ReasonItem("TRANSFER", "Chuyển kho"));
            _cboReason.DisplayMember = "Text";

            foreach (var e in _emps.Search()) _cboEmployee.Items.Add(new Item(e.Id, e.FullName));
            _cboEmployee.DisplayMember = "Text";

            foreach (var p in _parts.Search(null, true)) _cboPart.Items.Add(new Item(p.Id, p.Code + " - " + p.Name));
            _cboPart.DisplayMember = "Text";

            if (_cboWarehouse.Items.Count > 0) _cboWarehouse.SelectedIndex = 0;
            if (_cboReason.Items.Count > 0) _cboReason.SelectedIndex = 0;
            if (_cboPart.Items.Count > 0) _cboPart.SelectedIndex = 0;
        }

        private void BtnAddItem_Click(object sender, EventArgs e)
        {
            if (!(_cboPart.SelectedItem is Item it) || it.Id <= 0) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng."); return; }
            if (!decimal.TryParse(_txtQty.Text, out var qty) || qty <= 0) { FormUtil.ShowWarning("Vui lòng nhập số lượng."); return; }
            if (!decimal.TryParse(_txtPrice.Text, out var price) || price < 0) { FormUtil.ShowWarning("Vui lòng nhập giá bán."); return; }

            foreach (var ex in _items)
                if (ex.PartId == it.Id) { ex.Quantity += qty; ex.SalePrice = price; RefreshGrid(); return; }

            _items.Add(new StockOutInvoiceItem { PartId = it.Id, PartCode = it.Text.Split(' ')[0], PartName = it.Text.Split('-')[1].Trim(), Quantity = qty, SalePrice = price });
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            _grid.Rows.Clear();
            foreach (var it in _items) _grid.Rows.Add(it.PartCode, it.PartName, it.Quantity, it.SalePrice, it.TotalAmount);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!(_cboWarehouse.SelectedItem is Item w) || w.Id <= 0) { FormUtil.ShowWarning("Vui lòng chọn kho."); return; }
            if (_items.Count == 0) { FormUtil.ShowWarning("Chưa có dòng phụ tùng nào."); return; }
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.CreateStockOut(w.Id,
                    (_cboEmployee.SelectedItem as Item)?.Id > 0 ? (int?)((_cboEmployee.SelectedItem) as Item).Id : null,
                    (_cboReason.SelectedItem as ReasonItem)?.Code ?? "SALE",
                    _txtRef.Text.Trim(), _txtNote.Text.Trim(), _items);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }

        private class Item
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public Item(int id, string text) { Id = id; Text = text; }
        }

        private class ReasonItem
        {
            public string Code { get; set; }
            public string Text { get; set; }
            public ReasonItem(string code, string text) { Code = code; Text = text; }
        }
    }

    /// <summary>CountCreateDialog - Tạo phiếu kiểm kho.</summary>
    public partial class CountCreateDialog : Form
    {
        private readonly WarehouseService _svc;
        private ComboBox _cboWarehouse;
        private GTextBox _txtNote;

        public CountCreateDialog(WarehouseService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            foreach (var w in _svc.GetWarehouses()) _cboWarehouse.Items.Add(new Item(w.Id, w.Name));
            _cboWarehouse.DisplayMember = "Text";
            if (_cboWarehouse.Items.Count > 0) _cboWarehouse.SelectedIndex = 0;
        }

        private void InitializeComponent()
        {
            Text = "Tạo phiếu kiểm kho";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(420, 220);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lbl = new Label { Text = "Kho", Location = new Point(40, 30), AutoSize = true };
            _cboWarehouse = new ComboBox { Location = new Point(40, 50), Width = 340, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Ghi chú", Location = new Point(40, 90), AutoSize = true };
            _txtNote = new GTextBox { Location = new Point(40, 110), Width = 340, Font = new Font("Segoe UI", 11) };
            var btn = ThemeManager.CreateButton("TẠO PHIẾU", "primary", 140);
            btn.Location = new Point(240, 160);
            btn.Click += (s, e) =>
            {
                if (!(_cboWarehouse.SelectedItem is Item it) || it.Id <= 0) { FormUtil.ShowWarning("Vui lòng chọn kho."); return; }
                var op = _svc.CreateInventoryCount(it.Id, _txtNote.Text.Trim());
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            };
            Controls.AddRange(new Control[] { lbl, _cboWarehouse, lbl2, _txtNote, btn });
        }

        private class Item
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public Item(int id, string text) { Id = id; Text = text; }
        }
    }

    /// <summary>CountExecuteDialog - Nhập số lượng thực tế khi kiểm kho.</summary>
    public partial class CountExecuteDialog : Form
    {
        private readonly InventoryCount _ic;
        private readonly WarehouseService _svc;
        private DataGridView _grid;
        private Button _btnComplete;

        public CountExecuteDialog(InventoryCount ic, WarehouseService svc)
        {
            _ic = ic;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Kiểm kho " + _ic.Code;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 520);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var hint = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(15, 12, 0, 0),
                Font = new Font("Segoe UI", 10),
                ForeColor = ThemeManager.Palette.TextMuted,
                Text = "Nhập số lượng thực tế ở cột 'Thực tế'. Chênh lệch được tính tự động."
            };

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H", "PartCode|Mã PT|90", "PartName|Phụ tùng|260", "SystemQuantity|Hệ thống|90|M",
                "ActualQuantity|Thực tế|90|M", "Difference|Chênh lệch|90|M");
            _grid.CellValueChanged += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex != 4) return;
                if (double.TryParse(_grid.Rows[e.RowIndex].Cells[4].Value?.ToString(), out var act))
                {
                    var sys = Convert.ToDouble(_grid.Rows[e.RowIndex].Cells[3].Value);
                    _grid.Rows[e.RowIndex].Cells[5].Value = act - sys;
                    var id = (int)_grid.Rows[e.RowIndex].Cells[0].Value;
                    _svc.UpdateCountItem(id, (decimal)act);
                }
            };
            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == 5 && _grid.Rows[e.RowIndex].Cells[5].Value != null)
                    e.CellStyle.ForeColor = Convert.ToDouble(_grid.Rows[e.RowIndex].Cells[5].Value) == 0
                        ? ThemeManager.Palette.TextMuted : ThemeManager.Palette.Danger;
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 55, Padding = new Padding(15, 10, 15, 0) };
            _btnComplete = ThemeManager.CreateButton("HOÀN TẤT KIỂM KHO", "success", 170);
            _btnComplete.Dock = DockStyle.Right;
            _btnComplete.Click += (s, e) =>
            {
                if (!FormUtil.Confirm("Hoàn tất? Tồn kho sẽ được cập nhật theo số liệu thực tế.")) return;
                var op = _svc.CompleteInventoryCount(_ic.Id);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            };
            bottom.Controls.Add(_btnComplete);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(hint);
        }

        private void LoadData()
        {
            _grid.Rows.Clear();
            foreach (var it in _svc.GetInventoryCountItems(_ic.Id))
                _grid.Rows.Add(it.Id, it.PartCode, it.PartName, it.SystemQuantity, it.ActualQuantity ?? it.SystemQuantity, it.Difference);
        }
    }

    /// <summary>AdjustDialog - Điều chỉnh tồn kho.</summary>
    public partial class AdjustDialog : Form
    {
        private readonly WarehouseService _svc;
        private readonly PartService _parts = new PartService();
        private ComboBox _cboPart, _cboWarehouse;
        private GTextBox _txtQty, _txtReason;

        public AdjustDialog(WarehouseService svc)
        {
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            foreach (var p in _parts.Search()) _cboPart.Items.Add(new Item(p.Id, p.Code + " - " + p.Name));
            foreach (var w in _svc.GetWarehouses()) _cboWarehouse.Items.Add(new Item(w.Id, w.Name));
            _cboPart.DisplayMember = "Text";
            _cboWarehouse.DisplayMember = "Text";
            if (_cboPart.Items.Count > 0) _cboPart.SelectedIndex = 0;
            if (_cboWarehouse.Items.Count > 0) _cboWarehouse.SelectedIndex = 0;
        }

        private void InitializeComponent()
        {
            Text = "Điều chỉnh tồn kho";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 300);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lblP = new Label { Text = "Phụ tùng", Location = new Point(40, 30), AutoSize = true };
            _cboPart = new ComboBox { Location = new Point(40, 50), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            var lblW = new Label { Text = "Kho", Location = new Point(40, 90), AutoSize = true };
            _cboWarehouse = new ComboBox { Location = new Point(40, 110), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            var lblQ = new Label { Text = "Tồn mới", Location = new Point(40, 150), AutoSize = true };
            _txtQty = new GTextBox { Location = new Point(40, 170), Width = 380, Font = new Font("Segoe UI", 11) };
            var lblR = new Label { Text = "Lý do (*)", Location = new Point(40, 210), AutoSize = true };
            _txtReason = new GTextBox { Location = new Point(40, 230), Width = 380, Font = new Font("Segoe UI", 11) };

            var btn = ThemeManager.CreateButton("ĐIỀU CHỈNH", "warning", 130);
            btn.Location = new Point(290, 265);
            btn.Click += (s, e) =>
            {
                if (!(_cboPart.SelectedItem is Item p) || !(_cboWarehouse.SelectedItem is Item w)) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng và kho."); return; }
                if (!decimal.TryParse(_txtQty.Text, out var qty)) { FormUtil.ShowWarning("Vui lòng nhập tồn mới."); return; }
                var op = _svc.AdjustInventory(p.Id, w.Id, qty, _txtReason.Text.Trim());
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowError(op.Message);
            };

            Controls.AddRange(new Control[] { lblP, _cboPart, lblW, _cboWarehouse, lblQ, _txtQty, lblR, _txtReason, btn });
        }

        private class Item
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public Item(int id, string text) { Id = id; Text = text; }
        }
    }
}
