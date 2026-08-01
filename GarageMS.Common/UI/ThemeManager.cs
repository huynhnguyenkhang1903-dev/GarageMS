using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GarageMS.Common.UI
{
    /// <summary>
    /// ThemeManager - Quản lý chủ đề giao diện (Light/Dark) toàn cục.
    /// Áp màu sắc ERP hiện đại cho Form và toàn bộ Control con.
    /// </summary>
    public static class ThemeManager
    {
        public enum ThemeMode { Light, Dark }

        public static ThemeMode Current { get; private set; } = ThemeMode.Light;

        public static ThemePalette Palette => Current == ThemeMode.Dark ? _dark : _light;

        private static readonly ThemePalette _light = new ThemePalette
        {
            WindowBack = Color.FromArgb(245, 245, 245),
            PanelBack = Color.White,
            SidebarBack = Color.FromArgb(17, 17, 17),
            SidebarFore = Color.White,
            RibbonBack = Color.White,
            Primary = Color.FromArgb(17, 17, 17),
            PrimaryDark = Color.Black,
            Accent = Color.FromArgb(68, 68, 68),
            TextColor = Color.FromArgb(17, 17, 17),
            TextMuted = Color.FromArgb(110, 110, 110),
            Border = Color.FromArgb(212, 212, 212),
            GridHeaderBack = Color.FromArgb(51, 51, 51),
            GridHeaderFore = Color.White,
            Success = Color.FromArgb(40, 40, 40),
            Danger = Color.FromArgb(17, 17, 17),
            Warning = Color.FromArgb(80, 80, 80),
            Info = Color.FromArgb(60, 60, 60),
            InputBack = Color.White,
            Hover = Color.FromArgb(229, 229, 229)
        };

        private static readonly ThemePalette _dark = new ThemePalette
        {
            WindowBack = Color.Black,
            PanelBack = Color.FromArgb(26, 26, 26),
            SidebarBack = Color.Black,
            SidebarFore = Color.White,
            RibbonBack = Color.FromArgb(26, 26, 26),
            Primary = Color.FromArgb(60, 60, 60),
            PrimaryDark = Color.Black,
            Accent = Color.FromArgb(170, 170, 170),
            TextColor = Color.FromArgb(240, 240, 240),
            TextMuted = Color.FromArgb(150, 150, 150),
            Border = Color.FromArgb(51, 51, 51),
            GridHeaderBack = Color.FromArgb(42, 42, 42),
            GridHeaderFore = Color.White,
            Success = Color.FromArgb(90, 90, 90),
            Danger = Color.FromArgb(120, 120, 120),
            Warning = Color.FromArgb(100, 100, 100),
            Info = Color.FromArgb(85, 85, 85),
            InputBack = Color.FromArgb(20, 20, 20),
            Hover = Color.FromArgb(42, 42, 42)
        };

        public static void ApplyMode(ThemeMode mode)
        {
            Current = mode;
        }

        /// <summary>
        /// Áp chủ đề cho một Form và toàn bộ control con (đệ quy).
        /// </summary>
        public static void Apply(Control root)
        {
            var p = Palette;
            root.BackColor = p.WindowBack;
            root.ForeColor = p.TextColor;
            ApplyRecursive(root, p);
            if (root is Form f)
            {
                f.BackColor = p.WindowBack;
                f.ForeColor = p.TextColor;
            }
        }

        private static void ApplyRecursive(Control ctrl, ThemePalette p)
        {
            foreach (Control child in ctrl.Controls)
            {
                if (child is DataGridView dgv)
                {
                    dgv.BackgroundColor = p.PanelBack;
                    dgv.BorderStyle = BorderStyle.None;
                    dgv.EnableHeadersVisualStyles = false;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = p.GridHeaderBack;
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = p.GridHeaderFore;
                    dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                    dgv.DefaultCellStyle.BackColor = p.PanelBack;
                    dgv.DefaultCellStyle.ForeColor = p.TextColor;
                    dgv.DefaultCellStyle.SelectionBackColor = p.Primary;
                    dgv.DefaultCellStyle.SelectionForeColor = Color.White;
                    dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9);
                    dgv.GridColor = p.Border;
                    dgv.RowHeadersVisible = false;
                    dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                    dgv.MultiSelect = false;
                    dgv.AlternatingRowsDefaultCellStyle.BackColor =
                        Current == ThemeMode.Dark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(248, 250, 252);
                    dgv.AlternatingRowsDefaultCellStyle.ForeColor = p.TextColor;
                    dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                }
                else if (child is TextBoxBase tb)
                {
                    tb.BackColor = p.InputBack;
                    tb.ForeColor = p.TextColor;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                    tb.Font = new Font("Segoe UI", 10);
                }
                else if (child is ComboBox cb)
                {
                    cb.BackColor = p.InputBack;
                    cb.ForeColor = p.TextColor;
                    cb.FlatStyle = FlatStyle.Flat;
                    cb.Font = new Font("Segoe UI", 10);
                }
                else if (child is DateTimePicker dtp)
                {
                    dtp.CalendarMonthBackground = p.InputBack;
                    dtp.ForeColor = p.TextColor;
                    dtp.Font = new Font("Segoe UI", 10);
                }
                else if (child is CheckBox chk || child is RadioButton rdo)
                {
                    child.ForeColor = p.TextColor;
                    child.BackColor = Color.Transparent;
                }
                else if (child is ButtonBase btn)
                {
                    if (btn.Tag?.ToString() == "primary")
                    {
                        btn.BackColor = p.Primary;
                        btn.ForeColor = Color.White;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;
                        btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                    }
                    else if (btn.Tag?.ToString() == "danger")
                    {
                        btn.BackColor = p.Danger;
                        btn.ForeColor = Color.White;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;
                        btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                    }
                    else if (btn.Tag?.ToString() == "success")
                    {
                        btn.BackColor = p.Success;
                        btn.ForeColor = Color.White;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;
                        btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                    }
                    else if (btn.Tag?.ToString() == "outline")
                    {
                        btn.BackColor = p.PanelBack;
                        btn.ForeColor = p.TextColor;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderColor = p.Border;
                        btn.FlatAppearance.BorderSize = 1;
                        btn.Font = new Font("Segoe UI", 10);
                    }
                    else if (btn.Tag?.ToString() == "nav")
                    {
                        btn.BackColor = Color.Transparent;
                        btn.ForeColor = p.SidebarFore;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;
                        btn.Font = new Font("Segoe UI", 9.5f);
                    }
                    else
                    {
                        btn.BackColor = p.PanelBack;
                        btn.ForeColor = p.TextColor;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderColor = p.Border;
                        btn.FlatAppearance.BorderSize = 1;
                        btn.Font = new Font("Segoe UI", 10);
                    }
                }
                else if (child is Panel || child is GroupBox || child is FlowLayoutPanel)
                {
                    if (child.Tag?.ToString() == "panel")
                        child.BackColor = p.PanelBack;
                    else if (child.Tag?.ToString() == "sidebar")
                    {
                        child.BackColor = p.SidebarBack;
                        child.ForeColor = p.SidebarFore;
                    }
                    else if (child.Tag?.ToString() == "card")
                    {
                        child.BackColor = p.PanelBack;
                        child.ForeColor = p.TextColor;
                    }
                    else if (child.Tag?.ToString() == "ribbon")
                    {
                        child.BackColor = p.RibbonBack;
                    }
                    else
                        child.BackColor = p.WindowBack;
                    child.ForeColor = p.TextColor;
                }
                else
                {
                    child.BackColor = p.WindowBack;
                    child.ForeColor = p.TextColor;
                }

                if (child is Label lbl && lbl.Tag?.ToString() == "title")
                    lbl.Font = new Font("Segoe UI", 14, FontStyle.Bold);

                if (child.HasChildren)
                    ApplyRecursive(child, p);
            }
        }

        /// <summary>
        /// Tạo nút theo kiểu (primary/danger/success/outline).
        /// </summary>
        public static Button CreateButton(string text, string style, int width = 120, int height = 36)
        {
            var btn = new Button { Text = text, Tag = style, Width = width, Height = height, Cursor = Cursors.Hand };
            btn.UseVisualStyleBackColor = false;
            return btn;
        }

        /// <summary>
        /// Tạo Panel card (nền trắng bo góc).
        /// </summary>
        public static Panel CreateCard()
        {
            var panel = new Panel { Tag = "card", Dock = DockStyle.Fill };
            return panel;
        }

        /// <summary>
        /// Tạo Label tiêu đề.
        /// </summary>
        public static Label CreateTitle(string text, int size = 14)
        {
            return new Label
            {
                Text = text,
                Tag = "title",
                Font = new Font("Segoe UI", size, FontStyle.Bold),
                AutoSize = true,
                ForeColor = Palette.TextColor
            };
        }
    }

    public class ThemePalette
    {
        public Color WindowBack { get; set; }
        public Color PanelBack { get; set; }
        public Color SidebarBack { get; set; }
        public Color SidebarFore { get; set; }
        public Color RibbonBack { get; set; }
        public Color Primary { get; set; }
        public Color PrimaryDark { get; set; }
        public Color Accent { get; set; }
        public Color TextColor { get; set; }
        public Color TextMuted { get; set; }
        public Color Border { get; set; }
        public Color GridHeaderBack { get; set; }
        public Color GridHeaderFore { get; set; }
        public Color Success { get; set; }
        public Color Danger { get; set; }
        public Color Warning { get; set; }
        public Color Info { get; set; }
        public Color InputBack { get; set; }
        public Color Hover { get; set; }
    }
}
