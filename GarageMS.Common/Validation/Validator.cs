using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GarageMS.Common.Validation
{
    /// <summary>
    /// Validator - Bộ xác thực dữ liệu đầu vào (chống dữ liệu rác, duplicate).
    /// </summary>
    public static class Validator
    {
        public static bool IsEmail(string email)
        {
            return !string.IsNullOrWhiteSpace(email)
                   && Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static bool IsPhone(string phone)
        {
            return !string.IsNullOrWhiteSpace(phone)
                   && Regex.IsMatch(phone, @"^0[0-9]{8,10}$|^\+?[0-9]{9,12}$");
        }

        public static bool IsPlateNumber(string plate)
        {
            return !string.IsNullOrWhiteSpace(plate)
                   && Regex.IsMatch(plate.Trim(), @"^[0-9]{2}[A-Z]{1,2}(-[0-9]{3,5}\.[0-9]{1,2})?$");
        }

        public static bool IsVin(string vin)
        {
            return !string.IsNullOrWhiteSpace(vin) && vin.Trim().Length == 17
                   && Regex.IsMatch(vin.Trim(), @"^[A-HJ-NPR-Z0-9]+$");
        }

        public static bool IsNumeric(object value)
        {
            if (value == null) return false;
            decimal d;
            return decimal.TryParse(value.ToString(), out d);
        }

        public static bool IsRequired(string value)
        {
            return !string.IsNullOrWhiteSpace(value);
        }

        public static bool IsPositive(decimal value)
        {
            return value >= 0;
        }

        /// <summary>
        /// Chống SQL Injection: kiểm tra chuỗi không chứa các ký tự/đoạn nguy hiểm.
        /// (Lớp DAL vẫn dùng tham số hóa - đây là lớp phòng thủ thứ hai).
        /// </summary>
        public static bool ContainsSqlInjection(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            var dangerous = new[]
            {
                "--", ";--", "/*", "*/", "@@", "char(", "nchar(", "varchar(",
                "nvarchar(", "alter ", "create ", "drop ", "exec ", "execute ",
                "insert ", "delete ", "update ", "xp_", "sp_", "union select", "waitfor", "shutdown"
            };
            var lower = input.ToLowerInvariant();
            return dangerous.Any(d => lower.Contains(d));
        }

        /// <summary>
        /// Cắt chuỗi về tối đa maxLength (tránh vượt giới hạn cột).
        /// </summary>
        public static string Truncate(string value, int maxLength)
        {
            if (value == null) return null;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
