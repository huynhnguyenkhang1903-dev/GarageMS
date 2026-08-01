using System;
using System.Data;
using System.IO;
using System.Text;

namespace GarageMS.Common.Reports
{
    /// <summary>
    /// ExcelExporter - Xuất dữ liệu ra Excel (định dạng SpreadsheetML 2003,
    /// không cần thư viện ngoài, mở được trên Excel 2003 trở lên) và CSV.
    /// </summary>
    public static class ExcelExporter
    {
        /// <summary>
        /// Xuất DataTable ra file .xls (SpreadsheetML 2003).
        /// </summary>
        public static bool ExportToExcel(DataTable table, string filePath, out string error, string sheetName = "Sheet1")
        {
            error = null;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
                sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:html=\"http://www.w3.org/TR/REC-html40\">");
                sb.AppendLine("<Styles>");
                sb.AppendLine("<Style ss:ID=\"Default\" ss:Name=\"Normal\"><Alignment ss:Vertical=\"Center\"/><Font ss:FontName=\"Segoe UI\" ss:Size=\"11\"/></Style>");
                sb.AppendLine("<Style ss:ID=\"Header\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#1E3A8A\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/></Style>");
                sb.AppendLine("<Style ss:ID=\"Number\"><NumberFormat ss:Format=\"#,##0\"/></Style>");
                sb.AppendLine("<Style ss:ID=\"Money\"><NumberFormat ss:Format=\"#,##0 &quot;đ&quot;\"/></Style>");
                sb.AppendLine("</Styles>");

                sb.Append("<Worksheet ss:Name=\"").Append(EscapeXml(sheetName)).AppendLine("\">");
                sb.AppendLine("<Table>");

                // Hàng tiêu đề
                sb.AppendLine("<Row ss:Height=\"22\">");
                foreach (DataColumn col in table.Columns)
                {
                    sb.Append("<Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">")
                      .Append(EscapeXml(col.ColumnName))
                      .AppendLine("</Data></Cell>");
                }
                sb.AppendLine("</Row>");

                // Dữ liệu
                foreach (DataRow row in table.Rows)
                {
                    sb.AppendLine("<Row>");
                    foreach (DataColumn col in table.Columns)
                    {
                        var val = row[col];
                        string styleId = "";
                        if (IsNumericType(col.DataType)) styleId = " ss:StyleID=\"Money\"";
                        sb.Append("<Cell" + styleId + ">");
                        if (val == null || val == DBNull.Value)
                        {
                            sb.Append("<Data ss:Type=\"String\"></Data>");
                        }
                        else if (col.DataType == typeof(DateTime))
                        {
                            var dt = (DateTime)val;
                            sb.Append("<Data ss:Type=\"DateTime\">").Append(dt.ToString("yyyy-MM-dd'T'HH:mm:ss.fff")).Append("</Data>");
                        }
                        else if (IsNumericType(col.DataType))
                        {
                            sb.Append("<Data ss:Type=\"Number\">").Append(Convert.ToDouble(val).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("</Data>");
                        }
                        else
                        {
                            sb.Append("<Data ss:Type=\"String\">").Append(EscapeXml(val.ToString())).Append("</Data>");
                        }
                        sb.AppendLine("</Cell>");
                    }
                    sb.AppendLine("</Row>");
                }

                sb.AppendLine("</Table>");
                sb.AppendLine("</Worksheet>");
                sb.AppendLine("</Workbook>");

                var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                File.WriteAllBytes(filePath, bytes);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Xuất DataTable ra file .csv với BOM UTF-8 (mở được tiếng Việt trong Excel).
        /// </summary>
        public static bool ExportToCsv(DataTable table, string filePath, out string error)
        {
            error = null;
            try
            {
                var sb = new StringBuilder();
                for (int c = 0; c < table.Columns.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    sb.Append('"').Append(table.Columns[c].ColumnName.Replace("\"", "\"\"")).Append('"');
                }
                sb.AppendLine();

                foreach (DataRow row in table.Rows)
                {
                    for (int c = 0; c < table.Columns.Count; c++)
                    {
                        if (c > 0) sb.Append(',');
                        var val = row[c];
                        var s = val == null || val == DBNull.Value ? "" : val.ToString();
                        if (table.Columns[c].DataType == typeof(DateTime) && val is DateTime)
                            s = ((DateTime)val).ToString("dd/MM/yyyy HH:mm");
                        sb.Append('"').Append(s.Replace("\"", "\"\"")).Append('"');
                    }
                    sb.AppendLine();
                }

                File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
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

        private static string EscapeXml(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                    .Replace("\"", "&quot;").Replace("'", "&apos;");
        }
    }
}
