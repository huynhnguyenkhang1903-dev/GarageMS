using System;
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
    /// frmPromotion - Khuyến mãi: khách hàng tạo đề xuất, admin duyệt/từ chối.
    /// </summary>
    public partial class frmPromotion : Form
    {
        private readonly PromotionService _svc = new PromotionService();
        private GTextBox _txtSearch;
        private ComboBox _cboStatus;
        private DataGridView _grid;
        private Button _btnAdd, _btnDetail, _btnApprove, _btnReject, _btnDelete;

        public frmPromotion()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Khuyến mãi";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ KHUYẾN MÃI", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã, tiêu đề, khách...", Width = 260, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData();

            _cboStatus = new ComboBox { Location = new Point(295, 60), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboStatus.Items.Add("(Tất cả)");
            _cboStatus.Items.AddRange(new[] { "PENDING", "APPROVED", "REJECTED", "CANCELLED" });
            _cboStatus.SelectedIndex = 0;
            _cboStatus.SelectedIndexChanged += (s, e) => LoadData();

            _btnAdd = ThemeManager.CreateButton(SessionContext.IsCustomer ? "Tạo khuyến mãi" : "Thêm khuyến mãi", "primary", 140);
            _btnDetail = ThemeManager.CreateButton("Chi tiết", "outline", 90);
            _btnApprove = ThemeManager.CreateButton("Duyệt", "success", 90);
            _btnReject = ThemeManager.CreateButton("Từ chối", "danger", 90);
            _btnDelete = ThemeManager.CreateButton("Xóa", "danger", 90);

            _btnAdd.Visible = SessionContext.HasPermission(Perm.PromotionCreate);
            _btnApprove.Visible = SessionContext.HasPermission(Perm.PromotionApprove);
            _btnReject.Visible = SessionContext.HasPermission(Perm.PromotionApprove);
            _btnDelete.Visible = SessionContext.HasPermission(Perm.PromotionDelete);

            var x = 470;
            foreach (var b in new[] { _btnAdd, _btnDetail, _btnApprove, _btnReject, _btnDelete })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnAdd.Click += (s, e) => Edit(null);
            _btnDetail.Click += (s, e) => ShowDetail(Selected());
            _btnApprove.Click += BtnApprove_Click;
            _btnReject.Click += BtnReject_Click;
            _btnDelete.Click += BtnDelete_Click;

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ShowDetail(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_cboStatus);
            Controls.Add(_btnAdd);
            Controls.Add(_btnDetail);
            Controls.Add(_btnApprove);
            Controls.Add(_btnReject);
            Controls.Add(_btnDelete);
        }

        private void LoadData()
        {
            string status = _cboStatus.SelectedIndex <= 0 ? null : _cboStatus.SelectedItem.ToString();
            var list = _svc.Search(_txtSearch.Text, status, SessionContext.ScopeCustomerId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã|100",
                "Title|Tiêu đề|240",
                "DiscountDisplay|% Giảm|80",
                "StartDate|Bắt đầu|120|S",
                "EndDate|Kết thúc|120|S",
                "StatusDisplay|Trạng thái|110",
                "CustomerName|Khách đề xuất|170",
                "Description|Mô tả|240");
            _grid.Rows.Clear();
            foreach (var p in list)
                _grid.Rows.Add(p.Id, p.Code, p.Title, p.DiscountDisplay, p.StartDate, p.EndDate, p.StatusDisplay,
                               string.IsNullOrEmpty(p.CustomerName) ? "(Gara)" : p.CustomerName, p.Description);
        }

        private Promotion Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            var id = Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
            return _svc.GetById(id);
        }

        private void Edit(Promotion p)
        {
            using (var dlg = new PromotionEditDialog(p, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void ShowDetail(Promotion p)
        {
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn khuyến mãi."); return; }
            var msg = "Mã: " + p.Code + "\nTiêu đề: " + p.Title +
                      "\nChiết khấu: " + p.DiscountDisplay +
                      "\nHiệu lực: " + FormUtil.FormatDateOnly(p.StartDate) + " → " + FormUtil.FormatDateOnly(p.EndDate) +
                      "\nTrạng thái: " + p.StatusDisplay +
                      "\nKhách đề xuất: " + (string.IsNullOrEmpty(p.CustomerName) ? "(Gara)" : p.CustomerName) +
                      (string.IsNullOrEmpty(p.Description) ? "" : "\n\nMô tả:\n" + p.Description) +
                      (string.IsNullOrEmpty(p.Note) ? "" : "\n\nGhi chú: " + p.Note) +
                      (string.IsNullOrEmpty(p.RejectReason) ? "" : "\nLý do từ chối: " + p.RejectReason);
            FormUtil.ShowInfo(msg, "Chi tiết khuyến mãi");
        }

        private void BtnApprove_Click(object sender, EventArgs e)
        {
            var p = Selected();
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn khuyến mãi."); return; }
            if (p.Status != "PENDING") { FormUtil.ShowWarning("Chỉ duyệt được khuyến mãi ở trạng thái chờ duyệt."); return; }
            if (!FormUtil.Confirm("Duyệt khuyến mãi \"" + p.Title + "\" (" + p.DiscountDisplay + ")?")) return;
            var op = _svc.Approve(p.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }

        private void BtnReject_Click(object sender, EventArgs e)
        {
            var p = Selected();
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn khuyến mãi."); return; }
            if (p.Status != "PENDING") { FormUtil.ShowWarning("Chỉ từ chối được khuyến mãi ở trạng thái chờ duyệt."); return; }
            using (var dlg = new PromotionRejectDialog())
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var op = _svc.Reject(p.Id, dlg.Reason);
                if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
                else FormUtil.ShowError(op.Message);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var p = Selected();
            if (p == null) { FormUtil.ShowWarning("Vui lòng chọn khuyến mãi."); return; }
            if (!FormUtil.Confirm("Xóa khuyến mãi \"" + p.Title + "\"?")) return;
            var op = _svc.Delete(p.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// PromotionEditDialog - Tạo đề xuất khuyến mãi.
    /// </summary>
    public partial class PromotionEditDialog : Form
    {
        private readonly Promotion _promo;
        private readonly PromotionService _svc;
        private GTextBox _txtTitle, _txtDiscount, _txtDescription, _txtNote;
        private DateTimePicker _dtpStart, _dtpEnd;

        public PromotionEditDialog(Promotion promo, PromotionService svc)
        {
            _promo = promo;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Tạo đề xuất khuyến mãi";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(520, 400);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _txtTitle = new GTextBox { PlaceholderText = "Tiêu đề khuyến mãi (*)", Location = new Point(40, 40), Width = 440, Font = new Font("Segoe UI", 11) };
            var lbl1 = new Label { Text = "Tiêu đề (*)", Location = new Point(40, 20), AutoSize = true };

            _txtDiscount = new GTextBox { PlaceholderText = "Chiết khấu % (1-100)", Location = new Point(40, 100), Width = 200, Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Chiết khấu % (*)", Location = new Point(40, 80), AutoSize = true };

            _dtpStart = new DateTimePicker { Location = new Point(300, 100), Width = 180, Font = new Font("Segoe UI", 11) };
            var lbl3 = new Label { Text = "Bắt đầu (*)", Location = new Point(300, 80), AutoSize = true };

            _dtpEnd = new DateTimePicker { Location = new Point(40, 160), Width = 200, Font = new Font("Segoe UI", 11) };
            var lbl4 = new Label { Text = "Kết thúc (*)", Location = new Point(40, 140), AutoSize = true };

            _txtDescription = new GTextBox { PlaceholderText = "Mô tả nội dung khuyến mãi", Location = new Point(40, 220), Width = 440, Font = new Font("Segoe UI", 11) };
            var lbl5 = new Label { Text = "Mô tả", Location = new Point(40, 200), AutoSize = true };

            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Location = new Point(40, 280), Width = 440, Font = new Font("Segoe UI", 11) };
            var lbl6 = new Label { Text = "Ghi chú", Location = new Point(40, 260), AutoSize = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(370, 350);
            btnSave.Click += BtnSave_Click;

            Controls.AddRange(new Control[] { lbl1, _txtTitle, lbl2, _txtDiscount, lbl3, _dtpStart, lbl4, _dtpEnd, lbl5, _txtDescription, lbl6, _txtNote, btnSave });
        }

        private void LoadValues()
        {
            _dtpStart.Value = DateTime.Today;
            _dtpEnd.Value = DateTime.Today.AddDays(14);
            if (_promo == null) return;
            _txtTitle.Text = _promo.Title;
            _txtDiscount.Text = _promo.DiscountPercent.ToString("0.#");
            if (_promo.StartDate.HasValue) _dtpStart.Value = _promo.StartDate.Value;
            if (_promo.EndDate.HasValue) _dtpEnd.Value = _promo.EndDate.Value;
            _txtDescription.Text = _promo.Description;
            _txtNote.Text = _promo.Note;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtTitle.Text)) { FormUtil.ShowWarning("Vui lòng nhập tiêu đề."); return; }
            if (!decimal.TryParse(_txtDiscount.Text, out var disc) || disc <= 0 || disc > 100)
            { FormUtil.ShowWarning("Chiết khấu phải từ 1% đến 100%."); return; }

            var p = new Promotion
            {
                Id = _promo?.Id ?? 0,
                Title = _txtTitle.Text.Trim(),
                Description = _txtDescription.Text.Trim(),
                DiscountPercent = disc,
                StartDate = _dtpStart.Value,
                EndDate = _dtpEnd.Value,
                Status = "PENDING",
                ProposedByCustomerId = _promo?.ProposedByCustomerId ?? SessionContext.CurrentCustomerId,
                Note = _txtNote.Text.Trim()
            };
            var op = _svc.Create(p);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowWarning(op.Message);
        }
    }

    /// <summary>
    /// PromotionRejectDialog - Nhập lý do từ chối khuyến mãi.
    /// </summary>
    public partial class PromotionRejectDialog : Form
    {
        private GTextBox _txtReason;

        public string Reason { get { return _txtReason.Text.Trim(); } }

        public PromotionRejectDialog()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
        }

        private void InitializeComponent()
        {
            Text = "Từ chối khuyến mãi";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(420, 180);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lbl = new Label { Text = "Lý do từ chối (*)", Location = new Point(40, 20), AutoSize = true };
            _txtReason = new GTextBox { PlaceholderText = "Nhập lý do...", Location = new Point(40, 45), Width = 340, Font = new Font("Segoe UI", 11) };

            var btnOk = ThemeManager.CreateButton("TỪ CHỐI", "danger", 110);
            btnOk.Location = new Point(270, 100);
            btnOk.Click += BtnOk_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(170, 100);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lbl, _txtReason, btnOk, btnCancel });
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtReason.Text)) { FormUtil.ShowWarning("Vui lòng nhập lý do từ chối."); return; }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
