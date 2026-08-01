using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.Common.Reports;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmInvoice - Quản lý hóa đơn và thanh toán.
    /// </summary>
    public partial class frmInvoice : Form
    {
        private readonly InvoiceService _svc = new InvoiceService();
        private GTextBox _txtSearch;
        private ComboBox _cboStatus;
        private DataGridView _grid;
        private Button _btnDetail, _btnPay, _btnVoid;

        public frmInvoice()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Hóa đơn & thu tiền";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var title = ThemeManager.CreateTitle("QUẢN LÝ HÓA ĐƠN & THU TIỀN", 16);
            title.Location = new Point(20, 12);

            _txtSearch = new GTextBox { PlaceholderText = "Tìm mã hóa đơn, khách hàng, biển số...", Width = 300, Font = new Font("Segoe UI", 10) };
            _txtSearch.Location = new Point(20, 60);
            _txtSearch.TextChanged += (s, e) => LoadData();

            _cboStatus = new ComboBox { Location = new Point(335, 60), Width = 170, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
            _cboStatus.Items.Add("(Tất cả trạng thái)");
            _cboStatus.Items.AddRange(new[] { "Chưa thanh toán", "Thanh toán một phần", "Đã thanh toán", "Đã hủy" });
            _cboStatus.SelectedIndex = 0;
            _cboStatus.SelectedIndexChanged += (s, e) => LoadData();

            _btnDetail = ThemeManager.CreateButton("Chi tiết", "primary", 100);
            _btnPay = ThemeManager.CreateButton("Thu tiền", "success", 100);
            _btnVoid = ThemeManager.CreateButton("Hủy hóa đơn", "danger", 110);

            var x = 520;
            foreach (var b in new[] { _btnDetail, _btnPay, _btnVoid })
            {
                b.Location = new Point(x, 53);
                x += b.Width + 10;
            }
            _btnDetail.Click += (s, e) => OpenDetail(Selected());
            _btnPay.Click += (s, e) => Pay(Selected());
            _btnVoid.Click += (s, e) => Void(Selected());

            _btnPay.Visible = SessionContext.HasPermission(Perm.PaymentCreate);
            _btnVoid.Visible = SessionContext.HasPermission(Perm.InvoiceVoid);

            _grid = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenDetail(Selected()); };

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            body.Controls.Add(_grid);

            Controls.Add(body);
            Controls.Add(title);
            Controls.Add(_txtSearch);
            Controls.Add(_cboStatus);
            Controls.Add(_btnDetail);
            Controls.Add(_btnPay);
            Controls.Add(_btnVoid);
        }

        private void LoadData()
        {
            string status = _cboStatus.SelectedIndex <= 0 ? null : InvoiceCode(_cboStatus.SelectedItem.ToString());
            var list = _svc.Search(_txtSearch.Text, status, SessionContext.ScopeCustomerId);
            _grid.Columns.Clear();
            FormUtil.SetupGrid(_grid,
                "Id|ID|50|H",
                "Code|Mã hóa đơn|110",
                "CustomerName|Khách hàng|180",
                "PlateNumber|Biển số|100",
                "InvoiceDate|Ngày lập|130|D",
                "TotalAmount|Tổng tiền|130|M",
                "PaidAmount|Đã thu|120|M",
                "DebtAmount|Còn nợ|120|M",
                "StatusDisplay|Trạng thái|120",
                "CreatedBy|Người lập|110");
            _grid.Rows.Clear();
            foreach (var i in list)
            {
                _grid.Rows.Add(i.Id, i.Code, i.CustomerName, i.PlateNumber, i.InvoiceDate,
                    i.TotalAmount, i.PaidAmount, i.DebtAmount, i.StatusDisplay, i.CreatedBy);
            }
        }

        private string InvoiceCode(string display)
        {
            switch (display)
            {
                case "Chưa thanh toán": return "UNPAID";
                case "Thanh toán một phần": return "PARTIAL";
                case "Đã thanh toán": return "PAID";
                case "Đã hủy": return "VOID";
                default: return null;
            }
        }

        private Invoice Selected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells[0].Value == null) return null;
            return _svc.GetById(Convert.ToInt32(_grid.CurrentRow.Cells[0].Value));
        }

        private void OpenDetail(Invoice inv)
        {
            if (inv == null) { FormUtil.ShowWarning("Vui lòng chọn hóa đơn."); return; }
            using (var dlg = new InvoiceDetailDialog(inv.Id, _svc))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void Pay(Invoice inv)
        {
            if (inv == null) { FormUtil.ShowWarning("Vui lòng chọn hóa đơn."); return; }
            if (inv.Status == "VOID") { FormUtil.ShowWarning("Hóa đơn đã hủy không thể thu tiền."); return; }
            using (var dlg = new PaymentDialog(_svc, inv.Id, inv.DebtAmount))
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void Void(Invoice inv)
        {
            if (inv == null) { FormUtil.ShowWarning("Vui lòng chọn hóa đơn."); return; }
            if (inv.Status == "VOID") { FormUtil.ShowWarning("Hóa đơn này đã hủy."); return; }
            if (!FormUtil.Confirm("Hủy hóa đơn \"" + inv.Code + "\"? Hành động này không hoàn tác được.")) return;
            var op = _svc.Void(inv.Id);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); LoadData(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// InvoiceDetailDialog - Chi tiết hóa đơn: các khoản mục và lịch sử thanh toán.
    /// </summary>
    public partial class InvoiceDetailDialog : Form
    {
        private readonly int _invId;
        private readonly InvoiceService _svc;
        private Label _lblHeader, _lblDebt;
        private DataGridView _gridItems, _gridPayments;
        private Button _btnPay, _btnVoid, _btnPrint, _btnEdit, _btnClose;

        public InvoiceDetailDialog(int invId, InvoiceService svc)
        {
            _invId = invId;
            _svc = svc;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            Reload();
        }

        private void InitializeComponent()
        {
            Text = "Chi tiết hóa đơn";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 620);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            _lblHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Padding = new Padding(15, 10, 0, 0),
                ForeColor = ThemeManager.Palette.TextColor
            };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 330 };

            _gridItems = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var lblItems = new Label { Text = "  CÁC KHOẢN MỤC", Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = ThemeManager.Palette.TextMuted, Padding = new Padding(5, 5, 0, 0) };
            split.Panel1.Controls.Add(_gridItems);
            split.Panel1.Controls.Add(lblItems);

            _gridPayments = new DataGridView { Dock = DockStyle.Fill, Tag = "card" };
            var lblPay = new Label { Text = "  LỊCH SỬ THANH TOÁN", Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = ThemeManager.Palette.TextMuted, Padding = new Padding(5, 5, 0, 0) };
            split.Panel2.Controls.Add(_gridPayments);
            split.Panel2.Controls.Add(lblPay);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12, 10, 12, 10), Tag = "card" };
            _lblDebt = new Label { Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, Location = new Point(15, 16), ForeColor = ThemeManager.Palette.Danger };

            _btnPay = ThemeManager.CreateButton("Thu tiền", "success", 100, 34);
            _btnVoid = ThemeManager.CreateButton("Hủy hóa đơn", "danger", 120, 34);
            _btnPrint = ThemeManager.CreateButton("In hóa đơn", "outline", 100, 34);
            _btnEdit = ThemeManager.CreateButton("Sửa", "outline", 80, 34);
            _btnClose = ThemeManager.CreateButton("Đóng", "outline", 90, 34);
            _btnPay.Click += (s, e) => Pay();
            _btnVoid.Click += (s, e) => Void();
            _btnPrint.Click += (s, e) => Print();
            _btnEdit.Click += (s, e) => Edit();
            _btnClose.Click += (s, e) => Close();

            _btnPay.Visible = SessionContext.HasPermission(Perm.PaymentCreate);
            _btnVoid.Visible = SessionContext.HasPermission(Perm.InvoiceVoid);
            _btnPrint.Visible = SessionContext.HasPermission(Perm.InvoicePrint);
            _btnEdit.Visible = SessionContext.HasPermission(Perm.PaymentView);

            var bx = 560;
            foreach (var b in new[] { _btnPay, _btnVoid, _btnPrint, _btnEdit, _btnClose })
            {
                b.Location = new Point(bx, 10);
                bx += b.Width + 8;
            }
            bottom.Controls.Add(_lblDebt);
            bottom.Controls.Add(_btnPay);
            bottom.Controls.Add(_btnVoid);
            bottom.Controls.Add(_btnClose);

            Controls.Add(split);
            Controls.Add(bottom);
            Controls.Add(_lblHeader);
        }

        private void Reload()
        {
            var inv = _svc.GetById(_invId);
            if (inv == null) { FormUtil.ShowError("Không tìm thấy hóa đơn."); Close(); return; }
            _lblHeader.Text = inv.Code + " - " + inv.CustomerName + " (" + inv.PlateNumber + ") | " +
                              inv.StatusDisplay + " | Ngày lập: " + FormUtil.FormatDate(inv.InvoiceDate);
            _lblDebt.Text = "Tổng: " + FormUtil.FormatVnd(inv.TotalAmount) + " | Đã thu: " +
                            FormUtil.FormatVnd(inv.PaidAmount) + " | Còn nợ: " + FormUtil.FormatVnd(inv.DebtAmount);
            _btnPay.Enabled = inv.Status != "VOID";
            _btnVoid.Enabled = inv.Status != "VOID";
            _btnPrint.Enabled = inv.Status != "VOID";
            _btnEdit.Enabled = inv.Status != "VOID";

            var items = _svc.GetItems(_invId);
            _gridItems.Columns.Clear();
            FormUtil.SetupGrid(_gridItems,
                "ItemTypeDisplay|Loại|90",
                "Name|Tên|260",
                "Quantity|SL|70|N2",
                "UnitPrice|Đơn giá|110|M",
                "Discount|Giảm|100|M",
                "Amount|Thành tiền|120|M");
            _gridItems.Rows.Clear();
            foreach (var it in items)
                _gridItems.Rows.Add(it.ItemTypeDisplay, it.Name, it.Quantity, it.UnitPrice, it.Discount, it.Amount);

            var payments = _svc.GetPaymentsByInvoice(_invId);
            _gridPayments.Columns.Clear();
            FormUtil.SetupGrid(_gridPayments,
                "Code|Mã thu|110",
                "PaymentMethodName|Phương thức|130",
                "Amount|Số tiền|120|M",
                "PaymentDate|Ngày thu|130|D",
                "Reference|Số tham chiếu|130",
                "Note|Ghi chú|150",
                "CreatedBy|Người thu|110");
            _gridPayments.Rows.Clear();
            foreach (var p in payments)
                _gridPayments.Rows.Add(p.Code, p.PaymentMethodName, p.Amount, p.PaymentDate, p.Reference, p.Note, p.CreatedBy);
        }

        private void Pay()
        {
            var inv = _svc.GetById(_invId);
            if (inv.DebtAmount <= 0) { FormUtil.ShowInfo("Hóa đơn này đã thanh toán đủ."); return; }
            using (var dlg = new PaymentDialog(_svc, _invId, inv.DebtAmount))
                if (dlg.ShowDialog() == DialogResult.OK) Reload();
        }

        private void Void()
        {
            if (!FormUtil.Confirm("Hủy hóa đơn này?")) return;
            var op = _svc.Void(_invId);
            if (op.Success) { FormUtil.ShowSuccess(op.Message); Reload(); }
            else FormUtil.ShowError(op.Message);
        }

        private void Print()
        {
            var inv = _svc.GetById(_invId);
            if (inv == null || inv.Status == "VOID") return;
            using (var dlg = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "HoaDon_" + inv.Code + ".pdf" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var table = new System.Data.DataTable("InvoiceItems");
                table.Columns.Add("Loại", typeof(string));
                table.Columns.Add("Tên", typeof(string));
                table.Columns.Add("SL", typeof(decimal));
                table.Columns.Add("Đơn giá", typeof(decimal));
                table.Columns.Add("Giảm", typeof(decimal));
                table.Columns.Add("Thành tiền", typeof(decimal));
                foreach (var it in _svc.GetItems(_invId))
                    table.Rows.Add(it.ItemTypeDisplay, it.Name, it.Quantity, it.UnitPrice, it.Discount, it.Amount);

                var header = new Dictionary<string, string>
                {
                    ["Số hóa đơn"] = inv.Code,
                    ["Khách hàng"] = inv.CustomerName + " (" + inv.CustomerPhone + ")",
                    ["Biển số"] = inv.PlateNumber,
                    ["Ngày lập"] = FormUtil.FormatDate(inv.InvoiceDate),
                    ["Tạm tính"] = FormUtil.FormatVnd(inv.SubTotal),
                    ["Chiết khấu"] = FormUtil.FormatVnd(inv.DiscountAmount),
                    ["Thuế"] = inv.TaxPercent + "% (" + FormUtil.FormatVnd(inv.TaxAmount) + ")",
                    ["Tổng cộng"] = FormUtil.FormatVnd(inv.TotalAmount),
                    ["Đã thu"] = FormUtil.FormatVnd(inv.PaidAmount),
                    ["Còn nợ"] = FormUtil.FormatVnd(inv.DebtAmount),
                    ["Trạng thái"] = inv.StatusDisplay
                };
                var ok = PdfExporter.ExportTable(table, dlg.FileName, "HÓA ĐƠN " + inv.Code, out var error, header);
                if (ok)
                {
                    FormUtil.ShowSuccess("Đã xuất hóa đơn PDF.");
                    try { System.Diagnostics.Process.Start(dlg.FileName); } catch { }
                }
                else FormUtil.ShowError(error);
            }
        }

        private void Edit()
        {
            var inv = _svc.GetById(_invId);
            if (inv == null || inv.Status == "VOID") return;
            using (var dlg = new InvoiceEditDialog(_svc, inv))
                if (dlg.ShowDialog() == DialogResult.OK) Reload();
        }
    }

    /// <summary>
    /// PaymentDialog - Thu tiền cho hóa đơn.
    /// </summary>
    public partial class PaymentDialog : Form
    {
        private readonly InvoiceService _svc;
        private readonly int _invId;
        private readonly decimal _debt;
        private ComboBox _cboMethod;
        private GTextBox _txtAmount, _txtRef, _txtNote;

        public PaymentDialog(InvoiceService svc, int invId, decimal debt)
        {
            _svc = svc;
            _invId = invId;
            _debt = debt;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadMethods();
        }

        private void InitializeComponent()
        {
            Text = "Thu tiền";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(440, 300);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lblDebt = new Label
            {
                Text = "Còn nợ: " + FormUtil.FormatVnd(_debt),
                Location = new Point(40, 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = ThemeManager.Palette.Danger
            };

            _cboMethod = new ComboBox { Location = new Point(40, 55), Width = 360, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11), DisplayMember = "Text" };
            var lbl1 = new Label { Text = "Phương thức (*)", Location = new Point(40, 35), AutoSize = true };

            _txtAmount = new GTextBox { PlaceholderText = "Số tiền thu", Location = new Point(40, 105), Width = 180, Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Số tiền", Location = new Point(40, 85), AutoSize = true };

            _txtRef = new GTextBox { PlaceholderText = "Số tham chiếu", Location = new Point(240, 105), Width = 160, Font = new Font("Segoe UI", 11) };

            _txtNote = new GTextBox { PlaceholderText = "Ghi chú", Location = new Point(40, 155), Width = 360, Font = new Font("Segoe UI", 11) };

            var btnSave = ThemeManager.CreateButton("THU TIỀN", "success", 110);
            btnSave.Location = new Point(300, 220);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(190, 220);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblDebt, lbl1, _cboMethod, lbl2, _txtAmount, _txtRef, _txtNote, btnSave, btnCancel });
        }

        private void LoadMethods()
        {
            _cboMethod.Items.Clear();
            foreach (var m in _svc.GetPaymentMethods())
                _cboMethod.Items.Add(new ComboItem<PaymentMethod>(m, m.Name));
            if (_cboMethod.Items.Count > 0) _cboMethod.SelectedIndex = 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var m = (_cboMethod.SelectedItem as ComboItem<PaymentMethod>)?.Item;
            if (m == null) { FormUtil.ShowWarning("Vui lòng chọn phương thức thanh toán."); return; }
            if (!decimal.TryParse(_txtAmount.Text, out var amount) || amount <= 0) { FormUtil.ShowWarning("Số tiền không hợp lệ."); return; }

            var op = _svc.AddPayment(_invId, m.Id, amount, _txtRef.Text.Trim(), _txtNote.Text.Trim());
            if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }

    /// <summary>
    /// InvoiceEditDialog - Sửa thông tin hóa đơn (chiết khấu, ghi chú).
    /// </summary>
    public partial class InvoiceEditDialog : Form
    {
        private readonly InvoiceService _svc;
        private readonly Invoice _inv;
        private GTextBox _txtDiscount, _txtNote;

        public InvoiceEditDialog(InvoiceService svc, Invoice inv)
        {
            _svc = svc;
            _inv = inv;
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            LoadValues();
        }

        private void InitializeComponent()
        {
            Text = "Sửa hóa đơn";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(460, 260);
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            var lblInv = new Label
            {
                Text = _inv.Code + " - " + _inv.CustomerName + " | Tổng: " + FormUtil.FormatVnd(_inv.TotalAmount),
                Location = new Point(40, 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = ThemeManager.Palette.TextColor
            };

            _txtDiscount = new GTextBox { PlaceholderText = "Chiết khấu (VNĐ)", Location = new Point(40, 80), Width = 180, Font = new Font("Segoe UI", 11) };
            var lbl1 = new Label { Text = "Chiết khấu", Location = new Point(40, 60), AutoSize = true };

            _txtNote = new GTextBox { PlaceholderText = "Ghi chú hóa đơn", Location = new Point(240, 80), Width = 180, Font = new Font("Segoe UI", 11) };
            var lbl2 = new Label { Text = "Ghi chú", Location = new Point(240, 60), AutoSize = true };

            var btnSave = ThemeManager.CreateButton("LƯU", "primary", 110);
            btnSave.Location = new Point(310, 160);
            btnSave.Click += BtnSave_Click;
            var btnCancel = ThemeManager.CreateButton("Hủy", "outline", 90);
            btnCancel.Location = new Point(205, 160);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblInv, lbl1, _txtDiscount, lbl2, _txtNote, btnSave, btnCancel });
        }

        private void LoadValues()
        {
            _txtDiscount.Text = _inv.DiscountAmount.ToString("0");
            _txtNote.Text = _inv.Note;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(_txtDiscount.Text, out var disc) || disc < 0)
            { FormUtil.ShowWarning("Chiết khấu không hợp lệ."); return; }
            if (disc > _inv.SubTotal) { FormUtil.ShowWarning("Chiết khấu không được lớn hơn tạm tính (" + FormUtil.FormatVnd(_inv.SubTotal) + ")."); return; }

            var op = _svc.UpdateInfo(_inv.Id, disc, _txtNote.Text.Trim());
            if (op.Success) { FormUtil.ShowSuccess(op.Message); DialogResult = DialogResult.OK; Close(); }
            else FormUtil.ShowError(op.Message);
        }
    }
}
