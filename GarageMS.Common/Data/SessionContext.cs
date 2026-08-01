using System;

namespace GarageMS.Common.Data
{
    /// <summary>
    /// Lưu trữ trạng thái phiên làm việc hiện tại của ứng dụng:
    /// người dùng đang đăng nhập, quyền hạn, IP...
    /// </summary>
    public static class SessionContext
    {
        public static int? CurrentUserId { get; set; }
        public static string CurrentUsername { get; set; }
        public static string CurrentFullName { get; set; }
        public static string CurrentRoleName { get; set; }
        public static string CurrentRoleCode { get; set; }
        public static int? CurrentEmployeeId { get; set; }
        public static int? CurrentCustomerId { get; set; }
        public static string IpAddress { get; set; }
        public static string SessionToken { get; set; }
        public static bool MustChangePassword { get; set; }

        private static readonly System.Collections.Generic.HashSet<string> _permissions =
            new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static bool IsLoggedIn { get { return CurrentUserId.HasValue; } }

        /// <summary>
        /// Kiểm tra người dùng hiện tại có quyền theo mã quyền không.
        /// </summary>
        public static bool HasPermission(string permissionCode)
        {
            if (string.IsNullOrWhiteSpace(permissionCode)) return true;
            return _permissions.Contains(permissionCode);
        }

        public static void SetPermissions(System.Collections.Generic.IEnumerable<string> codes)
        {
            _permissions.Clear();
            if (codes != null)
                foreach (var c in codes) _permissions.Add(c);
        }

        public static void Reset()
        {
            CurrentUserId = null;
            CurrentUsername = null;
            CurrentFullName = null;
            CurrentRoleName = null;
            CurrentRoleCode = null;
            CurrentEmployeeId = null;
            CurrentCustomerId = null;
            IpAddress = null;
            SessionToken = null;
            _permissions.Clear();
        }
    }
}
