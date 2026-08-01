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
    /// frmRoles - Quản lý vai trò và phân quyền.
    /// </summary>
    public partial class frmRoles : Form
    {
        private readonly UserService _service = new UserService();

        private ListBox _lbRoles;
        private DataGridView _gridPerm;
        private Button _btnAddRole, _btnEditRole, _btnDeleteRole, _btnSavePerm;
        private Label _lblRoleInfo;

        public frmRoles()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadRoles();
        }

        private void InitializeComponent()
        {
            Text = "Quản lý vai trò & phân quyền";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var p = ThemeManager.Palette;

            var title = ThemeManager.CreateTitle("VAI TRÒ & PHÂN QUYỀN", 16);
            title.Location = new Point(20, 14);

            // Panel trái: danh sách vai trò
            var left = new Panel { BackColor = p.PanelBack, Location = new Point(20, 60), Size = new Size(280, 520), Padding = new Padding(10) };

            var lblRoles = new Label { Text = "DANH SÁCH VAI TRÒ", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = p.TextMuted, Location = new Point(10, 8), AutoSize = true };
            _lbRoles = new ListBox { Location = new Point(10, 30), Size = new Size(260, 380), Font = new Font("Segoe UI", 10), BorderStyle = BorderStyle.None };
            _lbRoles.SelectedIndexChanged += (s, e) => LoadPermissions();

            _btnAddRole = ThemeManager.CreateButton("Thêm vai trò", "primary", 130);
            _btnAddRole.Location = new Point(10, 420);
            _btnEditRole = ThemeManager.CreateButton("Sửa", "outline", 60);
            _btnEditRole.Location = new Point(150, 420);
            _btnDeleteRole = ThemeManager.CreateButton("Xóa", "danger", 90);
            _btnDeleteRole.Location = new Point(10, 470);

            _btnAddRole.Click += (s, e) => EditRole(null);
            _btnEditRole.Click += (s, e) => EditRole(SelectedRole());
            _btnDeleteRole.Click += BtnDeleteRole_Click;

            left.Controls.AddRange(new Control[] { lblRoles, _lbRoles, _btnAddRole, _btnEditRole, _btnDeleteRole });

            // Panel phải: phân quyền
            var right = new Panel { BackColor = p.PanelBack, Location = new Point(315, 60), Size = new Size(760, 520), Padding = new Padding(10) };

            _lblRoleInfo = new Label { Location = new Point(10, 8), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = p.TextColor };

            _gridPerm = new DataGridView { Location = new Point(10, 40), Size = new Size(740, 400), Tag = "grid" };
            _gridPerm.RowHeadersVisible = false;
            _gridPerm.AllowUserToAddRows = false;
            _gridPerm.AllowUserToDeleteRows = false;
            _gridPerm.CellContentClick += GridPerm_CellContentClick;

            _btnSavePerm = ThemeManager.CreateButton("LƯU PHÂN QUYỀN", "success", 180);
            _btnSavePerm.Location = new Point(10, 455);
            _btnSavePerm.Click += BtnSavePerm_Click;

            right.Controls.AddRange(new Control[] { _lblRoleInfo, _gridPerm, _btnSavePerm });

            Controls.Add(title);
            Controls.Add(left);
            Controls.Add(right);
        }

        private void LoadRoles()
        {
            _lbRoles.Items.Clear();
            foreach (var r in _service.GetRoles()) _lbRoles.Items.Add(r);
            _lbRoles.DisplayMember = "Name";
            if (_lbRoles.Items.Count > 0) _lbRoles.SelectedIndex = 0;
        }

        private Role SelectedRole() => _lbRoles.SelectedItem as Role;

        private void EditRole(Role role)
        {
            using (var dlg = new RoleEditDialog(role, _service))
            {
                if (dlg.ShowDialog() == DialogResult.OK) LoadRoles();
            }
        }

        private void BtnDeleteRole_Click(object sender, EventArgs e)
        {
            var r = SelectedRole();
            if (r == null) { FormUtil.ShowWarning("Vui lòng chọn vai trò."); return; }
            if (r.IsSystem) { FormUtil.ShowWarning("Không thể xóa vai trò hệ thống."); return; }
            if (!FormUtil.Confirm("Xóa vai trò \"" + r.Name + "\"?", "Xác nhận xóa")) return;

            var op = _service.DeleteRole(r.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadRoles(); }
            else FormUtil.ShowError(op.Message);
        }

        private void LoadPermissions()
        {
            var r = SelectedRole();
            if (r == null) { _gridPerm.Rows.Clear(); return; }

            _lblRoleInfo.Text = r.Name + (r.IsSystem ? "  (Hệ thống)" : "") + " — " + r.Code;
            var perms = _service.GetPermissionsByRole(r.Id);

            _gridPerm.Columns.Clear();
            _gridPerm.Columns.Add("Module", "Nhóm");
            _gridPerm.Columns.Add("Name", "Tên quyền");
            _gridPerm.Columns.Add("Code", "Mã");
            var colGrant = _gridPerm.Columns.Add("Grant", "Cấp");
            _gridPerm.Columns[colGrant].Width = 60;

            foreach (DataGridViewColumn c in _gridPerm.Columns)
            {
                if (c.Index != colGrant) c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            _gridPerm.Columns["Module"].FillWeight = 25;
            _gridPerm.Columns["Name"].FillWeight = 50;

            _gridPerm.Rows.Clear();
            foreach (var pm in perms)
            {
                var idx = _gridPerm.Rows.Add(pm.Module, pm.Name, pm.Code, pm.Granted);
                _gridPerm.Rows[idx].Tag = pm;
            }
        }

        private void GridPerm_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 3) return;
            var row = _gridPerm.Rows[e.RowIndex];
            row.Cells[3].Value = !(bool)row.Cells[3].Value;
        }

        private void BtnSavePerm_Click(object sender, EventArgs e)
        {
            var r = SelectedRole();
            if (r == null) { FormUtil.ShowWarning("Vui lòng chọn vai trò."); return; }

            var ids = new List<int>();
            foreach (DataGridViewRow row in _gridPerm.Rows)
            {
                if ((bool)row.Cells[3].Value && row.Tag is Permission pm) ids.Add(pm.Id);
            }

            var op = _service.SaveRolePermissions(r.Id, ids);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadPermissions(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// RoleEditDialog - Hộp thoại thêm/sửa vai trò.
    /// </summary>
    public partial class RoleEditDialog : Form
    {
        private readonly Role _role;
        private readonly UserService _service;
        private TextBox _txtCode, _txtName, _txtDesc;
        private CheckBox _chkActive;

        public RoleEditDialog(Role role, UserService service)
        {
            _role = role;
            _service = service;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            if (_role != null)
            {
                _txtCode.Text = _role.Code;
                _txtName.Text = _role.Name;
                _txtDesc.Text = _role.Description;
                _chkActive.Checked = _role.IsActive;
                _txtCode.ReadOnly = true;
            }
        }

        private void InitializeComponent()
        {
            Text = "Vai trò";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(420, 300);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lblCode = new Label { Text = "Mã vai trò", Location = new Point(40, 30), AutoSize = true };
            _txtCode = new TextBox { Location = new Point(40, 50), Width = 340, Font = new Font("Segoe UI", 11) };

            var lblName = new Label { Text = "Tên vai trò", Location = new Point(40, 85), AutoSize = true };
            _txtName = new TextBox { Location = new Point(40, 105), Width = 340, Font = new Font("Segoe UI", 11) };

            var lblDesc = new Label { Text = "Mô tả", Location = new Point(40, 140), AutoSize = true };
            _txtDesc = new TextBox { Location = new Point(40, 160), Width = 340, Height = 50, Multiline = true, Font = new Font("Segoe UI", 11) };

            _chkActive = new CheckBox { Text = "Hoạt động", AutoSize = true, Location = new Point(40, 220), Checked = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 120);
            btnSave.Location = new Point(260, 215);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { lblCode, _txtCode, lblName, _txtName, lblDesc, _txtDesc, _chkActive, btnSave });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var r = new Role
            {
                Id = _role?.Id ?? 0,
                Code = _txtCode.Text.Trim(),
                Name = _txtName.Text.Trim(),
                Description = _txtDesc.Text.Trim(),
                IsActive = _chkActive.Checked
            };
            var op = _service.SaveRole(r);
            if (op.Success)
            {
                FormUtil.ShowSuccess(op.Message);
                DialogResult = DialogResult.OK;
                Close();
            }
            else FormUtil.ShowWarning(op.Message);
        }
    }
}
