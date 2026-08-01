using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GarageMS.BUS;
using GarageMS.Common.UI;
using GarageMS.DTO;

namespace GarageMS
{
    /// <summary>
    /// frmDashboard - Trang tổng quan: thẻ thống kê, biểu đồ doanh thu, top khách hàng.
    /// </summary>
    public partial class frmDashboard : Form
    {
        private readonly DashboardService _svc = new DashboardService();

        public frmDashboard()
        {
            InitializeComponent();
            SetupUi();
            ThemeManager.Apply(this);
            ApplyAccents();
            LoadData();
        }

        private void ApplyAccents()
        {
            if (_statCards == null) return;
            foreach (var kv in _statCards)
                kv.Value.ForeColor = _accents[kv.Key];
            foreach (var kv in _topStrips)
                kv.Value.BackColor = _accents[kv.Key];
        }

        private void InitializeComponent()
        {
            Text = "Tổng quan";
            Font = new Font("Segoe UI", 10);
            Icon = UiResources.Icon;
        }

        private void SetupUi()
        {
            // Top row: stat cards
            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 110,
                Padding = new Padding(10, 10, 10, 0),
                AutoScroll = false
            };
            var card1 = MakeStatCard("Doanh thu hôm nay", "0 đ", ThemeManager.Palette.Success, "card1");
            var card2 = MakeStatCard("Doanh thu tháng", "0 đ", ThemeManager.Palette.Primary, "card2");
            var card3 = MakeStatCard("Đang sửa chữa", "0", ThemeManager.Palette.Info, "card3");
            var card4 = MakeStatCard("Tồn thấp", "0", ThemeManager.Palette.Warning, "card4");
            var card5 = MakeStatCard("Khách hàng", "0", ThemeManager.Palette.Accent, "card5");
            var card6 = MakeStatCard("Công nợ phải thu", "0 đ", ThemeManager.Palette.Danger, "card6");
            flow.Controls.AddRange(new Control[] { card1, card2, card3, card4, card5, card6 });
            Controls.Add(flow);

            // Charts
            _chartDaily = new BarChart();
            _chartMonthly = new BarChart();

            var lblDaily = new Label { Text = "DOANH THU 30 NGÀY", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = ThemeManager.Palette.TextMuted, TextAlign = ContentAlignment.BottomLeft, Tag = "title" };
            var lblMonthly = new Label { Text = "DOANH THU THEO THÁNG", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = ThemeManager.Palette.TextMuted, TextAlign = ContentAlignment.BottomLeft, Tag = "title" };

            var panelCharts = new Panel { Dock = DockStyle.Fill };
            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 520 };
            split.Panel1.Controls.Add(_chartDaily);
            split.Panel1.Controls.Add(lblDaily);
            split.Panel2.Controls.Add(_chartMonthly);
            split.Panel2.Controls.Add(lblMonthly);
            panelCharts.Controls.Add(split);

            var bottom = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            bottom.Controls.Add(panelCharts);

            var topArea = new Panel { Dock = DockStyle.Fill };
            topArea.Controls.Add(bottom);

            Controls.Add(topArea);

            _statCards = new Dictionary<string, Label> {
                { "card1", Find<Label>(card1, "value") },
                { "card2", Find<Label>(card2, "value") },
                { "card3", Find<Label>(card3, "value") },
                { "card4", Find<Label>(card4, "value") },
                { "card5", Find<Label>(card5, "value") },
                { "card6", Find<Label>(card6, "value") }
            };
            _accents = new Dictionary<string, Color> {
                { "card1", ThemeManager.Palette.Success },
                { "card2", ThemeManager.Palette.Primary },
                { "card3", ThemeManager.Palette.Info },
                { "card4", ThemeManager.Palette.Warning },
                { "card5", ThemeManager.Palette.Accent },
                { "card6", ThemeManager.Palette.Danger }
            };
            _topStrips = new Dictionary<string, Panel> {
                { "card1", Find<Panel>(card1, "strip") },
                { "card2", Find<Panel>(card2, "strip") },
                { "card3", Find<Panel>(card3, "strip") },
                { "card4", Find<Panel>(card4, "strip") },
                { "card5", Find<Panel>(card5, "strip") },
                { "card6", Find<Panel>(card6, "strip") }
            };
        }

        private static T Find<T>(Control parent, string name) where T : Control
        {
            foreach (Control c in parent.Controls)
                if (c.Name == name) return (T)c;
            return null;
        }

        private Dictionary<string, Label> _statCards;
        private Dictionary<string, Panel> _topStrips;
        private Dictionary<string, Color> _accents;
        private BarChart _chartDaily, _chartMonthly;

        private Panel MakeStatCard(string title, string value, Color accent, string name)
        {
            var card = new Panel { Tag = "card", Width = 190, Height = 88, Margin = new Padding(0, 0, 12, 0), Name = name };
            var top = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = accent, Name = "strip" };
            var lblTitle = new Label
            {
                Text = title,
                Location = new Point(12, 14),
                AutoSize = true,
                ForeColor = ThemeManager.Palette.TextMuted,
                Font = new Font("Segoe UI", 9)
            };
            var lblValue = new Label
            {
                Text = value,
                Name = "value",
                Location = new Point(12, 38),
                AutoSize = true,
                ForeColor = accent,
                Font = new Font("Segoe UI", 15, FontStyle.Bold)
            };
            card.Controls.Add(lblValue);
            card.Controls.Add(lblTitle);
            card.Controls.Add(top);
            return card;
        }

        private void LoadData()
        {
            try
            {
                var s = _svc.GetStats();
                _statCards["card1"].Text = FormUtil.FormatVnd(s.RevenueToday);
                _statCards["card2"].Text = FormUtil.FormatVnd(s.RevenueMonth);
                _statCards["card3"].Text = s.VehiclesInRepair.ToString();
                _statCards["card4"].Text = s.LowStockCount.ToString();
                _statCards["card5"].Text = s.TotalCustomers.ToString();
                _statCards["card6"].Text = FormUtil.FormatVnd(s.TotalDebt);

                _chartDaily.SetData(_svc.GetRevenueDaily(30), FormUtil.FormatVnd);
                _chartMonthly.SetData(FlattenMonthly(_svc.GetRevenueByMonth(DateTime.Now.Year)), FormUtil.FormatVnd);
            }
            catch (Exception ex)
            {
                FormUtil.ShowError(ex.Message);
            }
        }

        private List<ChartPoint> FlattenMonthly(List<ChartSeries> series)
        {
            var points = new List<ChartPoint>();
            if (series == null) return points;
            foreach (var ser in series)
            {
                foreach (var p in ser.Points)
                    points.Add(new ChartPoint { Label = p.Label, Value = p.Value });
            }
            return points;
        }
    }

    /// <summary>
    /// BarChart - Biểu đồ cột đơn giản tự vẽ.
    /// </summary>
    public class BarChart : Control
    {
        private List<ChartPoint> _data = new List<ChartPoint>();
        private Func<decimal, string> _formatter;

        public BarChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = ThemeManager.Palette.PanelBack;
            Padding = new Padding(10, 10, 10, 22);
        }

        public void SetData(List<ChartPoint> data, Func<decimal, string> formatter)
        {
            _data = data ?? new List<ChartPoint>();
            _formatter = formatter;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(ThemeManager.Palette.PanelBack))
                g.FillRectangle(bg, ClientRectangle);

            if (_data.Count == 0)
            {
                using (var brush = new SolidBrush(ThemeManager.Palette.TextMuted))
                    g.DrawString("Chưa có dữ liệu", new Font("Segoe UI", 10), brush, Width / 2 - 40, Height / 2);
                return;
            }

            var chart = new Rectangle(Padding.Left, Padding.Top, Width - Padding.Left - Padding.Right, Height - Padding.Top - Padding.Bottom);
            decimal maxVal = 1;
            foreach (var d in _data) if (d.Value > maxVal) maxVal = d.Value;

            float slot = (float)chart.Width / _data.Count;
            float barWidth = Math.Max(2, slot * 0.65f);

            using (var axisPen = new Pen(ThemeManager.Palette.Border))
                g.DrawLine(axisPen, chart.Left, chart.Bottom, chart.Right, chart.Bottom);

            for (int i = 0; i < _data.Count; i++)
            {
                float h = (float)(_data[i].Value / maxVal) * (chart.Height - 8);
                float x = chart.Left + i * slot + (slot - barWidth) / 2;
                float y = chart.Bottom - h;

                using (var grad = new LinearGradientBrush(new RectangleF(x, y, barWidth, h), ThemeManager.Palette.Accent, ThemeManager.Palette.Primary, 90f))
                    g.FillRectangle(grad, x, y, barWidth, Math.Max(1, h));

                if (slot > 18 && i % 2 == 0)
                {
                    using (var brush = new SolidBrush(ThemeManager.Palette.TextMuted))
                    {
                        var label = _data[i].Label;
                        if (label != null && label.Length > 6) label = label.Substring(0, 6);
                        var sf = new StringFormat { Alignment = StringAlignment.Center };
                        var rect = new RectangleF(chart.Left + i * slot, chart.Bottom + 3, slot, 16);
                        g.DrawString(label ?? "", new Font("Segoe UI", 7), brush, rect, sf);
                    }
                }
            }

            // Tooltip hiển thị giá trị
            var mp = PointToClient(Cursor.Position);
            if (ClientRectangle.Contains(mp))
            {
                int idx = (int)((mp.X - chart.Left) / slot);
                if (idx >= 0 && idx < _data.Count)
                {
                    using (var brush = new SolidBrush(ThemeManager.Palette.TextColor))
                    using (var bg = new SolidBrush(ThemeManager.Palette.PanelBack))
                    using (var pen = new Pen(ThemeManager.Palette.Border))
                    {
                        var text = (_formatter != null ? _formatter(_data[idx].Value) : _data[idx].Value.ToString());
                        var size = g.MeasureString(text, Font);
                        var tip = new RectangleF(mp.X + 10, mp.Y - 8, size.Width + 10, size.Height + 4);
                        g.FillRectangle(bg, tip);
                        g.DrawRectangle(pen, tip.X, tip.Y, tip.Width, tip.Height);
                        g.DrawString(text, Font, brush, tip.X + 5, tip.Y + 2);
                    }
                }
            }
        }
    }
}
