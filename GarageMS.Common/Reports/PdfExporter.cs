using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace GarageMS.Common.Reports
{
    /// <summary>
    /// PdfExporter - Xuất dữ liệu/báo cáo ra file PDF bằng PDFsharp.
    /// Hỗ trợ tiếng Việt thông qua font GDI+ (Segoe UI / Tahoma).
    /// </summary>
    public static class PdfExporter
    {
        /// <summary>
        /// Xuất DataTable thành bảng PDF cơ bản.
        /// </summary>
        public static bool ExportTable(DataTable table, string filePath, string title,
                                       out string error,
                                       IDictionary<string, string> headerInfo = null)
        {
            error = null;
            try
            {
                using (var doc = new PdfDocument())
                {
                    doc.Info.Title = title;
                    var page = doc.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    page.Orientation = PdfSharp.PageOrientation.Landscape;

                    double margin = 40;
                    double usable = page.Width.Point - margin * 2;
                    double y = margin;

                    var gfx = XGraphics.FromPdfPage(page);

                    // Tiêu đề
                    var titleFont = new XFont("Segoe UI", 16, XFontStyle.Bold);
                    var normalFont = new XFont("Segoe UI", 9, XFontStyle.Regular);
                    var boldFont = new XFont("Segoe UI", 9, XFontStyle.Bold);
                        gfx.DrawString(title, titleFont, XBrushes.Navy,
                            new XRect(0, y, page.Width.Point, 24), XStringFormats.TopCenter);
                        y += 30;

                        if (headerInfo != null)
                        {
                            foreach (var kv in headerInfo)
                            {
                                gfx.DrawString(kv.Key + ": " + kv.Value, normalFont, XBrushes.Black,
                                    new XRect(margin, y, usable, 16), XStringFormats.TopLeft);
                                y += 16;
                            }
                            y += 6;
                        }

                        // Độ rộng cột
                        int colCount = table.Columns.Count;
                        double colWidth = usable / colCount;

                        // Header bảng
                        var headerRect = new XRect(margin, y, usable, 22);
                        gfx.DrawRectangle(XBrushes.Navy, headerRect);
                        double x = margin;
                        for (int c = 0; c < colCount; c++)
                        {
                            gfx.DrawString(table.Columns[c].ColumnName, boldFont, XBrushes.White,
                                new XRect(x, y, colWidth - 4, 22), XStringFormats.CenterLeft);
                            x += colWidth;
                        }
                        y += 22;

                        // Dòng dữ liệu
                        bool alt = false;
                        foreach (DataRow row in table.Rows)
                        {
                            if (y > page.Height.Point - margin)
                            {
                                page = doc.AddPage();
                                page.Orientation = PdfSharp.PageOrientation.Landscape;
                                gfx.Dispose();
                                gfx = XGraphics.FromPdfPage(page);
                                y = margin;
                            }

                            x = margin;
                            var rowHeight = 18;
                            var rowBrush = new XSolidBrush(alt ? XColor.FromArgb(238, 242, 255) : XColors.White);
                            gfx.DrawRectangle(rowBrush, new XRect(margin, y, usable, rowHeight));

                            for (int c = 0; c < colCount; c++)
                            {
                                var val = row[c];
                                string text = val == null || val == DBNull.Value ? "" : val.ToString();
                                if (table.Columns[c].DataType == typeof(DateTime) && val is DateTime)
                                    text = ((DateTime)val).ToString("dd/MM/yyyy HH:mm");
                                if (IsNumericType(table.Columns[c].DataType) && val is decimal)
                                    text = Convert.ToDecimal(val).ToString("N0");
                                gfx.DrawString(text, normalFont, XBrushes.Black,
                                    new XRect(x, y, colWidth - 4, rowHeight), XStringFormats.CenterLeft);
                                x += colWidth;
                            }
                            y += rowHeight;
                            alt = !alt;
                        }

                        // Viền bảng
                        gfx.DrawRectangle(new XPen(XColors.LightGray), new XRect(margin, margin, usable, y - margin));
                        gfx.Dispose();

                    doc.Save(filePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool IsNumericType(Type t)
        {
            return t == typeof(int) || t == typeof(long) || t == typeof(decimal) ||
                   t == typeof(double) || t == typeof(float) || t == typeof(short) ||
                   t == typeof(byte);
        }
    }
}
