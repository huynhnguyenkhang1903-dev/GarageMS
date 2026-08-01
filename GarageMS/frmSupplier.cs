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
    /// frmSupplier - Quản lý nhà cung cấp.
    /// </summary>
    public partial class frmSupplier : Form
    {
        private readonly SupplierService _svc = new SupplierService();
        private TextBox _txtSearch;
        private DataGridView _grid;
        private Button _btnAdd, _btnEdit, _btnDelete;

        public frmSupplier()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý nhà cung cấp";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("NHÀ CUNG CẤP", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã, tên, SĐT...", Width = 300, Font = new Font("Segoe UI", 10) };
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
            var list = _svc.Search(keyword);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã|90",
                "Name|Tên nhà cung cấp|200",
                "ContactPerson|Người liên hệ|130",
                "Phone|SĐT|120",
                "Email|Email|160",
                "Address|Địa chỉ|200",
                "TaxCode|MST|110",
                "IsActive|Hoạt động|80");
            _grid.Rows.Clear();
            foreach (var s in list)
                _grid.Rows.Add(s.Id, s.Code, s.Name, s.ContactPerson, s.Phone, s.Email, s.Address, s.TaxCode,
                    s.IsActive ? "Có" : "Không");
        }

        private Supplier Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void Edit(Supplier s)
        {
            using (var dlg = new SupplierEditDialog(s, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var s = Selected();
            if (s == null) { FormUtil.ShowWarning("Vui lòng chọn nhà cung cấp."); return; }
            if (!FormUtil.Confirm("Xóa nhà cung cấp \"" + s.Name + "\"?", "Xác nhận xóa")) return;
            var op = _svc.Delete(s.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(_txtSearch.Text); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// SupplierEditDialog - Thêm/sửa nhà cung cấp.
    /// </summary>
    public partial class SupplierEditDialog : Form
    {
        private readonly Supplier _sup;
        private readonly SupplierService _svc;
        private GTextBox _txtCode, _txtName, _txtContact, _txtPhone, _txtEmail, _txtAddress, _txtTax, _txtNote;
        private CheckBox _chkActive;

        public SupplierEditDialog(Supplier sup, SupplierService svc)
        {
            _sup = sup;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Nhà cung cấp";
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
            _txtCode = AddText("Mã nhà cung cấp (*)", y);
            _txtName = AddText("Tên nhà cung cấp (*)", y + 55);
            _txtContact = AddText("Người liên hệ", y + 110);
            _txtPhone = AddText("Số điện thoại", y + 165);
            _txtEmail = AddText("Email", y + 220);
            _txtAddress = AddText("Địa chỉ", y + 275);
            _txtTax = AddText("Mã số thuế", y + 330);

            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Location = new Point(40, y + 385), Width = 380, Font = new Font("Segoe UI", 11) };
            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(300, y + 8), Checked = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(320, y + 425);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { _txtNote, _chkActive, btnSave });
        }

        private GTextBox AddText(string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(40, y - 20), AutoSize = true };
            var tb = new GTextBox { Location = new Point(40, y), Width = 380, Font = new Font("Segoe UI", 11) };
            Controls.Add(lbl);
            Controls.Add(tb);
            return tb;
        }

        private void LoadValues()
        {
            if (_sup == null)
            {
                var codes = new List<string>();
                foreach (var s in _svc.GetAllIncludingInactive()) codes.Add(s.Code);
                _txtCode.Text = FormUtil.NextCode("NCC", codes, 3);
                return;
            }
            _txtCode.Text = _sup.Code;
            _txtName.Text = _sup.Name;
            _txtContact.Text = _sup.ContactPerson;
            _txtPhone.Text = _sup.Phone;
            _txtEmail.Text = _sup.Email;
            _txtAddress.Text = _sup.Address;
            _txtTax.Text = _sup.TaxCode;
            _txtNote.Text = _sup.Note;
            _chkActive.Checked = _sup.IsActive;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var s = new Supplier
            {
                Id = _sup?.Id ?? 0,
                Code = _txtCode.Text.Trim(),
                Name = _txtName.Text.Trim(),
                ContactPerson = _txtContact.Text.Trim(),
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Address = _txtAddress.Text.Trim(),
                TaxCode = _txtTax.Text.Trim(),
                Note = _txtNote.Text.Trim(),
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
    }
}
