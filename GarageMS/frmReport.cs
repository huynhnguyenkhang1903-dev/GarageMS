using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmReport - Báo cáo: doanh thu, lợi nhuận, tồn kho, công nợ, chấm công, lương; xuất Excel/PDF.
    /// </summary>
    public partial class frmReport : Form
    {
        private readonly ReportService _svc = new ReportService();
        private ComboBox _cboType;
        private DateTimePicker _dtpFrom, _dtpTo;
        private DataGridView _grid;
        private Label _lblSummary;
        private Button _btnRun, _btnExcel, _btnPdf;

        public frmReport()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            RunReport();
        }

        private void InitializeComponent()
        {
            Text = "Báo cáo";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("BÁO CÁO", 16);
            title.Location = new Point(20, 12);

            _cboType = new ComboBox { Location = new Point(20, 60), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboType.Items.AddRange(new[] { "Doanh thu", "Lợi nhuận", "Tồn kho", "Công nợ khách hàng", "Chấm công", "Bảng lương" });
            _cboType.SelectedIndex = 0;
            _cboType.SelectedIndexChanged += (s, e) => RunReport();

            _dtpFrom = new DateTimePicker { Location = new Point(240, 60), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpTo = new DateTimePicker { Location = new Point(385, 60), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Font = new Font("Segoe UI", 10) };
            _dtpFrom.Value = new DateTime(DateTime.Today.Year, 1, 1);
            _dtpTo.Value = DateTime.Today;

            _btnRun = ThemeManager.CreateButton("Xem báo cáo", "primary", 120);
            _btnExcel = ThemeManager.CreateButton("Xuất Excel", "success", 110);
            _btnPdf = ThemeManager.CreateButton("Xuất PDF", "danger", 100);
            _btnRun.Location = new Point(540, 53);
            _btnExcel.Location = new Point(670, 53);
            _btnPdf.Location = new Point(790, 53);
            _btnRun.Click += (s, e) => RunReport();
            _btnExcel.Click += (s, e) => Export(true);
            _btnPdf.Click += (s, e) => Export(false);

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            _lblSummary = new Label { Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 11, FontStyle.Bold), Padding = new Padding(18, 8, 0, 0), ForeColor = ThemeManager.Palette.Danger };

            Controls.Add(body);
            Controls.Add(_lblSummary);
            Controls.Add(title);
            Controls.Add(_cboType);
            Controls.Add(_dtpFrom);
            Controls.Add(_dtpTo);
            Controls.Add(_btnRun);
            Controls.Add(_btnExcel);
            Controls.Add(_btnPdf);
        }

        private void RunReport()
        {
            var from = _dtpFrom.Value;
            var to = _dtpTo.Value;
            var rows = new System.Collections.Generic.List<ReportRow>();
            string summary = "";
            switch (_cboType.SelectedIndex)
            {
                case 0:
                    rows = _svc.GetRevenue(from, to);
                    break;
                case 1:
                    var p = _svc.GetProfitSummary(from, to);
                    rows = _svc.GetProfitDaily(from, to);
                    summary = "Doanh thu: " + FormUtil.FormatVnd(p.TotalRevenue) +
                              " | Lợi nhuận: " + FormUtil.FormatVnd(p.TotalProfit) +
                              " | DV: " + FormUtil.FormatVnd(p.ServiceRevenue) +
                              " | PT: " + FormUtil.FormatVnd(p.PartRevenue);
                    break;
                case 2:
                    rows = _svc.GetStock(null, false);
                    break;
                case 3:
                    rows = _svc.GetCustomerDebt();
                    break;
                case 4:
                    rows = _svc.GetAttendance(from, to);
                    break;
                case 5:
                    rows = _svc.GetSalary(null);
                    break;
            }
            _lblSummary.Text = summary;
            _lblSummary.Visible = !string.IsNullOrEmpty(summary);
            ShowRows(rows);
        }

        private void ShowRows(System.Collections.Generic.List<ReportRow> rows)
        {
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Date|Ngày|100|S",
                "Code|Mã|110",
                "CustomerName|Khách hàng/Đối tượng|190",
                "PlateNumber|Biển số|100",
                "Category|Nhóm|120",
                "ServiceRevenue|Doanh thu DV|120|M",
                "PartRevenue|Doanh thu PT|120|M",
                "TotalRevenue|Tổng doanh thu|130|M",
                "TotalProfit|Lợi nhuận|120|M",
                "TotalAmount|Số lượng/Tổng|120|M",
                "PaidAmount|Đã thu|110|M",
                "DebtAmount|Còn nợ|110|M",
                "Status|Trạng thái|90");
            _grid.Rows.Clear();
            foreach (var r in rows)
            {
                _grid.Rows.Add(r.Date, r.Code, r.CustomerName, r.PlateNumber, r.Category,
                    r.ServiceRevenue, r.PartRevenue, r.TotalRevenue, r.TotalProfit,
                    r.TotalAmount, r.PaidAmount, r.DebtAmount, r.Status);
            }
        }

        private void Export(bool excel)
        {
            var rows = _svc.GetRevenue(_dtpFrom.Value, _dtpTo.Value);
            var type = _cboType.SelectedItem.ToString();
            using (var dlg = new SaveFileDialog
            {
                Filter = excel ? "Excel files (*.xlsx)|*.xlsx" : "PDF files (*.pdf)|*.pdf",
                FileName = "BaoCao_" + type + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                OperationResult op;
                if (excel) op = _svc.ExportExcel(rows, dlg.FileName, "BÁO CÁO " + type.ToUpper());
                else op = _svc.ExportPdf(rows, dlg.FileName, "BÁO CÁO " + type.ToUpper());
                if (op.Success) { FormUtil.ShowSuccess("Đã xuất: " + dlg.FileName); }
                else FormUtil.ShowError(op.Message);
            }
        }
    }
}
