using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmStatistic - Thống kê top khách hàng/dịch vụ/phụ tùng/kỹ thuật viên.
    /// </summary>
    public partial class frmStatistic : Form
    {
        private readonly DashboardService _svc = new DashboardService();
        private ComboBox _cboType;
        private DateTimePicker _dtpFrom, _dtpTo;
        private DataGridView _grid;
        private Button _btnRun;

        public frmStatistic()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            RunStats();
        }

        private void InitializeComponent()
        {
            Text = "Thống kê top";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("THỐNG KÊ TOP", 16);
            title.Location = new Point(20, 12);

            _cboType = new ComboBox { Location = new Point(20, 60), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboType.Items.AddRange(new[] { "Top khách hàng", "Top dịch vụ", "Top phụ tùng", "Top kỹ thuật viên" });
            _cboType.SelectedIndex = 0;
            _cboType.SelectedIndexChanged += (s, e) => RunStats();

            _dtpFrom = new DateTimePicker { Location = new Point(260, 60), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpTo = new DateTimePicker { Location = new Point(405, 60), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpFrom.Value = new DateTime(DateTime.Today.Year, 1, 1);
            _dtpTo.Value = DateTime.Today;

            _btnRun = ThemeManager.CreateButton("Xem", "primary", 100);
            _btnRun.Location = new Point(555, 53);
            _btnRun.Click += (s, e) => RunStats();

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_cboType);
            Controls.Add(_dtpFrom);
            Controls.Add(_dtpTo);
            Controls.Add(_btnRun);
        }

        private void RunStats()
        {
            var from = _dtpFrom.Value;
            var to = _dtpTo.Value;
            List<GarageMS.DTO.TopItem> list;
            string nameCol = "Hạng mục";
            switch (_cboType.SelectedIndex)
            {
                case 0: list = _svc.GetTopCustomers(from, to); nameCol = "Khách hàng"; break;
                case 1: list = _svc.GetTopServices(from, to); nameCol = "Dịch vụ"; break;
                case 2: list = _svc.GetTopParts(from, to); nameCol = "Phụ tùng"; break;
                default: list = _svc.GetTopTechnicians(from, to); nameCol = "Kỹ thuật viên"; break;
            }
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã|90",
                "Name|" + nameCol + "|260",
                "Extra|Chi tiết|140",
                "Count|Lượt|80",
                "Value|Giá trị|130|M");
            _grid.Rows.Clear();
            foreach (var t in list)
                _grid.Rows.Add(t.Id, t.Code, t.Name, t.Extra, t.Count, t.Value);
        }
    }
}
