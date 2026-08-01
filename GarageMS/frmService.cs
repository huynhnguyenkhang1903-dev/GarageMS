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
    /// frmService - Danh mục dịch vụ sửa chữa.
    /// </summary>
    public partial class frmService : Form
    {
        private readonly ServiceCatalogService _svc = new ServiceCatalogService();
        private TextBox _txtSearch;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete;

        public frmService()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Danh mục dịch vụ";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("DANH MỤC DỊCH VỤ", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã, tên dịch vụ...", Width = 300, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

            _btnAdd = ThemeManager.CreateButton("Thêm mới", "primary", 110);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);

            var x = 340;
            foreach (var b in new[] { _btnAdd, _btnEdit, _btnDelete })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnEdit.Click += (s, e) => Edit(Selected());
            _btnDelete.Click += BtnDelete_Click;

            _btnAdd.Visible = SessionContext.HasPermission(Perm.ServiceCreate);
            _btnEdit.Visible = SessionContext.HasPermission(Perm.ServiceEdit);
            _btnDelete.Visible = SessionContext.HasPermission(Perm.ServiceDelete);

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
        }

        private void LoadData(string keyword = null)
        {
            var list = _svc.Search(keyword, SessionContext.ScopeCustomerId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã|90",
                "Name|Tên dịch vụ|220",
                "CategoryName|Nhóm|120",
                "Price|Giá bán|120|M",
                "Cost|Giá vốn|120|M",
                "DurationMinutes|Thời gian|100",
                "WarrantyMonths|Bảo hành (tháng)|120",
                "IsActive|Hoạt động|80");
            _grid.Rows.Clear();
            foreach (var s in list)
                _grid.Rows.Add(s.Id, s.Code, s.Name, s.CategoryName, s.Price, s.Cost,
                    s.DurationMinutes + " phút", s.WarrantyMonths, s.IsActive ? "Có" : "Không");
        }

        private Service Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void Edit(Service s)
        {
            using (var dlg = new ServiceEditDialog(s, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var s = Selected();
            if (s == null) { FormUtil.ShowWarning("Vui lòng chọn dịch vụ."); return; }
            if (!FormUtil.Confirm("Xóa dịch vụ \"" + s.Name + "\"?", "Xác nhận xóa")) return;
            var op = _svc.Delete(s.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// ServiceEditDialog - Thêm/sửa dịch vụ.
    /// </summary>
    public partial class ServiceEditDialog : Form
    {
        private readonly Service _sv;
        private readonly ServiceCatalogService _svc;
        private GTextBox _txtCode, _txtName, _txtPrice, _txtCost, _txtDuration, _txtWarranty, _txtDesc;
        private ComboBox _cboCategory;
        private CheckBox _chkActive;

        public ServiceEditDialog(Service sv, ServiceCatalogService svc)
        {
            _sv = sv;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Dịch vụ";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 460);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var y = 30;
            _txtCode = AddText("Mã dịch vụ (*)", y);
            _txtName = AddText("Tên dịch vụ (*)", y + 55);
            _cboCategory = AddCombo("Nhóm dịch vụ", y + 110);
            _txtPrice = AddText("Giá bán (VNĐ)", y + 165);
            _txtCost = AddText("Giá vốn (VNĐ)", y + 220);
            _txtDuration = AddText("Thời gian thực hiện (phút)", y + 275);
            _txtWarranty = AddText("Bảo hành (tháng)", y + 330);

            _txtDesc = new GTextBox
            {
                PlaceholderText = "Mô tả",
                Location = new Point(40, y + 385),
                Width = 380,
                Height = 40,
                Multiline = true,
                Font = new Font("Segoe UI", 10)
            };
            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(300, y + 8), Checked = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(320, y + 435);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtDesc, _chkActive, btnSave });
        }

        private GTextBox AddText(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 380, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private ComboBox AddCombo(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var cb = new ComboBox { Location = new Point(40, y), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(cb);
            return cb;
        }

        private void LoadValues()
        {
            _cboCategory.Items.Add(new CategoryItem(-1, "(Không chọn)"));
            foreach (var c in _svc.GetCategories()) _cboCategory.Items.Add(new CategoryItem(c.Id, c.Name));
            _cboCategory.DisplayMember = "Text";

            if (_sv == null)
            {
                var codes = new List<string>();
                foreach (var s in _svc.GetAllIncludingInactive()) codes.Add(s.Code);
                _txtCode.Text = FormUtil.NextCode("SV", codes, 3);
                _cboCategory.SelectedIndex = 0;
                return;
            }

            _txtCode.Text = _sv.Code;
            _txtName.Text = _sv.Name;
            _txtPrice.Text = _sv.Price.ToString("0.##");
            _txtCost.Text = _sv.Cost.ToString("0.##");
            _txtDuration.Text = _sv.DurationMinutes.ToString();
            _txtWarranty.Text = _sv.WarrantyMonths.ToString();
            _txtDesc.Text = _sv.Description;
            _chkActive.Checked = _sv.IsActive;
            SelectCategory(_sv.CategoryId);
        }

        private void SelectCategory(int id)
        {
            for (int i = 0; i < _cboCategory.Items.Count; i++)
                if (((CategoryItem)_cboCategory.Items[i]).Id == id) { _cboCategory.SelectedIndex = i; return; }
            _cboCategory.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var s = new Service
            {
                Id = _sv?.Id ?? 0,
                Code = _txtCode.Text.Trim(),
                Name = _txtName.Text.Trim(),
                CategoryId = ((CategoryItem)_cboCategory.SelectedItem)?.Id ?? -1,
                Price = decimal.TryParse(_txtPrice.Text, out var pr) ? pr : 0,
                Cost = decimal.TryParse(_txtCost.Text, out var co) ? co : 0,
                DurationMinutes = int.TryParse(_txtDuration.Text, out var du) ? du : 0,
                WarrantyMonths = int.TryParse(_txtWarranty.Text, out var wa) ? wa : 0,
                Description = _txtDesc.Text.Trim(),
                IsActive = _chkActive.Checked
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                var op = _svc.Save(s);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
                else FormUtil.ShowWarning(op.Message);
            }
            finally { Cursor = Cursors.Default; }
        }

        private class CategoryItem
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public CategoryItem(int id, string text) { Id = id; Text = text; }
        }
    }
}
