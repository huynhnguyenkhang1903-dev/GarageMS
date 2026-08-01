using System;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;

namespace GarageMS
{
    /// <summary>
    /// frmBackup - Sao lưu và khôi phục dữ liệu; lịch sử sao lưu.
    /// </summary>
    public partial class frmBackup : Form
    {
        private readonly SystemService _svc = new SystemService();
        private DataGridView _grid;
        private Button _btnBackup;

        public frmBackup()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Sao lưu dữ liệu";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("SAO LƯU DỮ LIỆU", 16);
            title.Location = new Point(20, 12);

            _btnBackup = ThemeManager.CreateButton("Sao lưu ngay", "primary", 130);
            _btnBackup.Location = new Point(20, 60);
            _btnBackup.Click += BtnBackup_Click;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_btnBackup);
        }

        private void LoadData()
        {
            var list = _svc.GetBackupLogs();
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "BackupType|Loại|80",
                "DatabaseName|CSDL|150",
                "SizeMB|Kích thước MB|100|N2",
                "StartedAt|Bắt đầu|130|D",
                "FinishedAt|Kết thúc|130|D",
                "Status|Trạng thái|100",
                "Note|Ghi chú|200",
                "CreatedBy|Người tạo|110");
            _grid.Rows.Clear();
            foreach (var b in list)
                _grid.Rows.Add(b.Id, b.BackupType, b.DatabaseName, b.SizeMB, b.StartedAt, b.FinishedAt, b.Status, b.Note, b.CreatedBy);
        }

        private void BtnBackup_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog { Description = "Chọn thư mục lưu file sao lưu" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                if (!FormUtil.Confirm("Bắt đầu sao lưu cơ sở dữ liệu? Ứng dụng có thể bị gián đoạn vài giây.")) return;
                Cursor = Cursors.WaitCursor;
                try
                {
                    var op = _svc.Backup(dlg.SelectedPath, "FULL");
                    if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
                    else FormUtil.ShowError(op.Message);
                }
                finally { Cursor = Cursors.Default; }
            }
        }
    }
}
