using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmLog - Xem nhật ký hệ thống theo module, từ khóa và khoảng thời gian.
    /// </summary>
    public partial class frmLog : Form
    {
        private readonly SystemService _svc = new SystemService();
        private ComboBox _cboModule;
        private GTextBox _txtKeyword;
        private DateTimePicker _dtpFrom, _dtpTo;
        private DataGridView _grid;
        private Button _btnRun;

        public frmLog()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Nhật ký hệ thống";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("NHẬT KÝ HỆ THỐNG", 16);
            title.Location = new Point(20, 12);

            _cboModule = new ComboBox { Location = new Point(20, 60), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboModule.Items.Add("Tất cả");
            _cboModule.Items.AddRange(new[] { "Auth", "Customer", "Vehicle", "Repair", "Invoice", "Warehouse", "HR", "Report", "Config", "Backup", "System" });
            _cboModule.SelectedIndex = 0;

            _txtKeyword = new GTextBox { PlaceholderText = "Từ khóa...", Location = new Point(185, 60), Width = 200, Font = new Font("Segoe UI", 10) };
            _dtpFrom = new DateTimePicker { Location = new Point(400, 60), Width = 120, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpTo = new DateTimePicker { Location = new Point(535, 60), Width = 120, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpFrom.Value = DateTime.Today.AddDays(-30);
            _dtpTo.Value = DateTime.Today;

            _btnRun = ThemeManager.CreateButton("Tìm", "primary", 90);
            _btnRun.Location = new Point(670, 53);
            _btnRun.Click += (s, e) => LoadData();

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_cboModule);
            Controls.Add(_txtKeyword);
            Controls.Add(_dtpFrom);
            Controls.Add(_dtpTo);
            Controls.Add(_btnRun);
        }

        private void LoadData()
        {
            var module = _cboModule.SelectedIndex == 0 ? null : _cboModule.SelectedItem.ToString();
            var keyword = string.IsNullOrWhiteSpace(_txtKeyword.Text) ? null : _txtKeyword.Text.Trim();
            var list = _svc.GetLogs(module, keyword, _dtpFrom.Value, _dtpTo.Value);

            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "CreatedAt|Thời gian|130|D",
                "Username|Người dùng|110",
                "Module|Module|90",
                "Action|Hành động|140",
                "TableName|Bảng|110",
                "RecordId|Mã bản ghi|90",
                "OldValue|Trước|160",
                "NewValue|Sau|160",
                "IpAddress|IP|110");
            _grid.Rows.Clear();
            foreach (var l in list)
                _grid.Rows.Add(l.Id, l.CreatedAt, l.Username, l.Module, l.Action, l.TableName, l.RecordId, l.OldValue, l.NewValue, l.IpAddress);
        }
    }
}
