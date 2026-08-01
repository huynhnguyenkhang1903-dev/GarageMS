using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmPart - Quản lý phụ tùng, vật tư (danh mục + tồn kho).
    /// </summary>
    public partial class frmPart : Form
    {
        private readonly PartService _svc = new PartService();
        private TextBox _txtSearch;
        private CheckBox _chkInStock;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete, _btnLowStock;

        public frmPart()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý phụ tùng";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("PHỤ TÙNG & VẬT TƯ", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã, tên, barcode...", Width = 280, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

            _chkInStock = new CheckBox { Text = "Còn hàng", AutoSize = true, Location = new Point(310, 63), Font = new Font("Segoe UI", 10) };
            _chkInStock.CheckedChanged += (s, e) => LoadData(_txtSearch.Text);

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);
            _btnLowStock = ThemeManager.CreateButton("Cảnh báo tồn thấp", "warning", 130);

            var x = 410;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnDelete, _btnLowStock })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(Selected());
            _btnDelete.Click += BtnDelete_Click;
            _btnLowStock.Click += (s, e) => LoadData(null, true);

            _btnAdd.Visible = SessionContext.HasPermission(Perm.PartCreate);
            _btnEdit.Visible = SessionContext.HasPermission(Perm.PartEdit);
            _btnDelete.Visible = SessionContext.HasPermission(Perm.PartDelete);
            _btnLowStock.Visible = SessionContext.HasPermission(Perm.PartView) && !SessionContext.IsCustomer;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Edit(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_chkInStock);
            Controls.Add(_btnAdd);
            Controls.Add(_btnEdit);
            Controls.Add(_btnDelete);
            Controls.Add(_btnLowStock);
        }

        private void LoadData(string keyword = null, bool lowStock = false)
        {
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã|80",
                "Barcode|Barcode|110",
                "Name|Tên phụ tùng|220",
                "CategoryName|Nhóm|100",
                "UnitName|ĐVT|60",
                "SupplierName|Nhà cung cấp|140",
                "CostPrice|Giá vốn|100|M",
                "SalePrice|Giá bán|100|M",
                "StockOnHand|Tồn kho|90|M",
                "MinStock|Tồn tối thiểu|90|M",
                "Location|Vị trí|70",
                "IsActive|Hoạt động|80");

            _grid.Rows.Clear();
            if (lowStock)
            {
                foreach (var p in _svc.GetLowStockItems())
                    AddRow(p);
            }
            else
            {
                foreach (var p in _svc.Search(keyword, _chkInStock.Checked, SessionContext.ScopeCustomerId))
                    AddRow(p);
            }
        }

        private void AddRow(Part p)
        {
            _grid.Rows.Add(p.Id, p.Code, p.Barcode, p.Name, p.CategoryName, p.UnitName, p.SupplierName,
                p.CostPrice, p.SalePrice, p.StockOnHand, p.MinStock, p.Location, p.IsActive ? "Có" : "Không");
        }

        private Part Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void Edit(Part p)
        {
            using (var dlg = new PartEditDialog(p, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var p = Selected();
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn phụ tùng."); return; }
            if (!FormUtil.Confirm("Xóa phụ tùng \"" + p.Name + "\"?", "Xác nhận xóa")) return;
            var op = _svc.Delete(p.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// PartEditDialog - Thêm/sửa phụ tùng.
    /// </summary>
    public partial class PartEditDialog : Form
    {
        private readonly Part _part;
        private readonly PartService _svc;
        private GTextBox _txtCode, _txtBarcode, _txtName, _txtCost, _txtSale, _txtMin, _txtLoc, _txtDesc, _txtWarranty;
        private ComboBox _cboCategory, _cboUnit, _cboSupplier;
        private CheckBox _chkActive;

        public PartEditDialog(Part part, PartService svc)
        {
            _part = part;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Phụ tùng";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(520, 520);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtCode = AddText("Mã phụ tùng (*)", y);
            _txtBarcode = AddText("Barcode (để trống tự sinh)", y + 55);
            _txtName = AddText("Tên phụ tùng (*)", y + 110);
            _cboCategory = AddCombo("Nhóm phụ tùng", y + 165);
            _cboUnit = AddCombo("Đơn vị tính", y + 210);
            _cboSupplier = AddCombo("Nhà cung cấp", y + 255);

            _txtCost = AddText("Giá vốn (VNĐ)", y + 300);
            _txtSale = AddText("Giá bán (VNĐ)", y + 345);
            _txtMin = AddText("Tồn tối thiểu", y + 390);
            _txtLoc = AddText("Vị trí lưu kho", y + 435);
            _txtWarranty = new GTextBox { PlaceholderText = "Bảo hành (tháng)", Width = 170, Font = new Font("Segoe UI", 11) };
            _txtWarranty.Location = new Point(300, y + 435);

            _txtDesc = new GTextBox { PlaceholderText = "Mô tả", Location = new Point(40, y + 480), Width = 440, Height = 40, Multiline = true, Font = new Font("Segoe UI", 10) };
            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(300, y + 8), Checked = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(380, y + 525);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtWarranty, _txtDesc, _chkActive, btnSave });
        }

        private GTextBox AddText(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 440, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private ComboBox AddCombo(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var cb = new ComboBox { Location = new Point(40, y), Width = 440, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(cb);
            return cb;
        }

        private void LoadValues()
        {
            _cboCategory.Items.Add(new Item(-1, "(Không chọn)"));
            foreach (var c in _svc.GetCategories()) _cboCategory.Items.Add(new Item(c.Id, c.Name));
            _cboCategory.DisplayMember = "Text";

            _cboUnit.Items.Add(new Item(-1, "(Không chọn)"));
            foreach (var u in _svc.GetUnits()) _cboUnit.Items.Add(new Item(u.Id, u.Name));
            _cboUnit.DisplayMember = "Text";

            _cboSupplier.Items.Add(new Item(-1, "(Không chọn)"));
            foreach (var s in _svc.Search()) _cboSupplier.Items.Add(new Item(s.Id, s.Name));
            _cboSupplier.DisplayMember = "Text";

            if (_part == null)
            {
                var codes = new List<string>();
                foreach (var p in _svc.GetAllIncludingInactive()) codes.Add(p.Code);
                _txtCode.Text = FormUtil.NextCode("PT", codes, 3);
                _cboCategory.SelectedIndex = 0;
                _cboUnit.SelectedIndex = 0;
                _cboSupplier.SelectedIndex = 0;
                return;
            }

            _txtCode.Text = _part.Code;
            _txtBarcode.Text = _part.Barcode;
            _txtName.Text = _part.Name;
            _txtCost.Text = _part.CostPrice.ToString("0.##");
            _txtSale.Text = _part.SalePrice.ToString("0.##");
            _txtMin.Text = _part.MinStock.ToString("0.##");
            _txtLoc.Text = _part.Location;
            _txtDesc.Text = _part.Description;
            _txtWarranty.Text = _part.WarrantyMonths.ToString();
            _chkActive.Checked = _part.IsActive;
            SelectItem(_cboCategory, _part.CategoryId ?? -1);
            SelectItem(_cboUnit, _part.UnitId ?? -1);
            SelectItem(_cboSupplier, _part.SupplierId ?? -1);
        }

        private void SelectItem(ComboBox cb, int id)
        {
            for (int i = 0; i < cb.Items.Count; i++)
                if (cb.Items[i] is Item it && it.Id == id) { cb.SelectedIndex = i; return; }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var p = new Part
            {
                Id = _part?.Id ?? 0,
                Code = _txtCode.Text.Trim(),
                Barcode = string.IsNullOrWhiteSpace(_txtBarcode.Text) ? null : _txtBarcode.Text.Trim(),
                Name = _txtName.Text.Trim(),
                CategoryId = ((Item)_cboCategory.SelectedItem)?.Id > 0 ? (int?)((Item)_cboCategory.SelectedItem).Id : null,
                UnitId = ((Item)_cboUnit.SelectedItem)?.Id > 0 ? (int?)((Item)_cboUnit.SelectedItem).Id : null,
                SupplierId = ((Item)_cboSupplier.SelectedItem)?.Id > 0 ? (int?)((Item)_cboSupplier.SelectedItem).Id : null,
                CostPrice = decimal.TryParse(_txtCost.Text, out var co) ? co : 0,
                SalePrice = decimal.TryParse(_txtSale.Text, out var sa) ? sa : 0,
                MinStock = decimal.TryParse(_txtMin.Text, out var mi) ? mi : 0,
                Location = _txtLoc.Text.Trim(),
                WarrantyMonths = int.TryParse(_txtWarranty.Text, out var wa) ? wa : 0,
                Description = _txtDesc.Text.Trim(),
                IsActive = _chkActive.Checked
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Save(p);
                if (!op.Success) { FormUtil.ShowWarning(op.Message); return; }

                if (string.IsNullOrEmpty(p.Barcode) && op.Id.HasValue)
                {
                    p.Id = op.Id.Value;
                    _svc.GenerateBarcode(p);
                }
                FormUtil.ShowSuccess(op.Message);
                DialogResult = DialogResult.OK;
                Close();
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
