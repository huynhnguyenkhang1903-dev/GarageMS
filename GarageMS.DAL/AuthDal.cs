using System;
using System.Data;
using System.Data.SqlClient;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// AuthDal - Truy xuất dữ liệu xác thực: đăng nhập, đăng ký, OTP, mật khẩu.
    /// </summary>
    public class AuthDal : BaseRepository
    {
        /// <summary>
        /// Lấy thông tin người dùng theo tên đăng nhập hoặc email.
        /// </summary>
        public UserAccount GetUserByIdentifier(string identifier)
        {
            var ds = DbHelper.ExecuteProcDataSet("sp_Login_GetUser",
                P("@Identifier", identifier));
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return null;
            return MapRow<UserAccount>(ds.Tables[0].Rows[0]);
        }

        public UserAccount GetUserById(int id)
        {
            return QuerySingle<UserAccount>(
                @"SELECT u.*, r.Name AS RoleName, r.Code AS RoleCode
                  FROM dbo.Users u JOIN dbo.Roles r ON r.Id = u.RoleId WHERE u.Id = @id",
                P("@id", id));
        }

        public UserAccount GetUserByEmail(string email)
        {
            return QuerySingle<UserAccount>(
                @"SELECT u.*, r.Name AS RoleName, r.Code AS RoleCode
                  FROM dbo.Users u JOIN dbo.Roles r ON r.Id = u.RoleId WHERE u.Email = @email",
                P("@email", email));
        }

        public UserAccount GetUserByUsername(string username)
        {
            return QuerySingle<UserAccount>(
                @"SELECT u.*, r.Name AS RoleName, r.Code AS RoleCode
                  FROM dbo.Users u JOIN dbo.Roles r ON r.Id = u.RoleId WHERE u.Username = @u",
                P("@u", username));
        }

        /// <summary>
        /// Ghi nhận đăng nhập thành công + tạo session.
        /// </summary>
        public void LoginSuccess(int userId, string token, DateTime expiresAt, string ip, string device)
        {
            DbHelper.ExecuteProcNonQuery("sp_Login_UpdateSuccess",
                P("@UserId", userId), P("@Token", token), P("@ExpiresAt", expiresAt),
                P("@IpAddress", ip), P("@Device", device));
        }

        /// <summary>
        /// Ghi nhận đăng nhập thất bại, trả về số lần thất bại và trạng thái khóa.
        /// </summary>
        public (int FailedCount, bool IsLocked, DateTime? LockoutEnd) LoginFailed(int userId)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_Login_UpdateFailed", P("@UserId", userId));
            if (dt.Rows.Count == 0) return (0, false, null);
            return (ToInt(dt.Rows[0]["FailedLoginCount"]) ?? 0,
                    ToBool(dt.Rows[0]["IsLocked"]),
                    dt.Rows[0]["LockoutEnd"] as DateTime?);
        }

        /// <summary>
        /// Đăng ký tài khoản mới. Ném Exception nếu trùng lặp.
        /// </summary>
        public int Register(string username, string passwordHash, string fullName, string email,
                            string phone, string roleCode, int? customerId, int? employeeId)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_RegisterUser",
                P("@Username", username), P("@PasswordHash", passwordHash),
                P("@FullName", fullName), P("@Email", email), P("@Phone", phone),
                P("@RoleCode", roleCode), P("@CustomerId", customerId), P("@EmployeeId", employeeId));
            if (dt.Rows.Count > 0) return ToInt(dt.Rows[0][0]) ?? 0;
            return 0;
        }

        /// <summary>
        /// Lưu mã OTP (hủy OTP cũ cùng mục đích).
        /// </summary>
        public void SaveOtp(int? userId, string email, string phone, string otpCode, string purpose, int expiresInMinutes)
        {
            DbHelper.ExecuteProcNonQuery("sp_SaveOtp",
                P("@UserId", userId), P("@Email", email), P("@Phone", phone),
                P("@OtpCode", otpCode), P("@Purpose", purpose),
                P("@ExpiresInMinutes", expiresInMinutes));
        }

        /// <summary>
        /// Xác thực OTP. Trả về UserId nếu hợp lệ, ngược lại null.
        /// </summary>
        public int? VerifyOtp(string email, string otpCode, string purpose)
        {
            var pUserId = new SqlParameter("@UserId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            DbHelper.ExecuteProcNonQuery("sp_VerifyOtp",
                P("@Email", email), P("@OtpCode", otpCode), P("@Purpose", purpose), pUserId);
            return pUserId.Value == DBNull.Value ? (int?)null : Convert.ToInt32(pUserId.Value);
        }

        /// <summary>
        /// Đổi mật khẩu (ghi lịch sử + ngăn đặt lại mật khẩu gần đây).
        /// </summary>
        public void ChangePassword(int userId, string newPasswordHash, bool checkHistory = true)
        {
            DbHelper.ExecuteProcNonQuery("sp_ChangePassword",
                P("@UserId", userId), P("@NewPasswordHash", newPasswordHash), P("@CheckHistory", checkHistory));
        }

        public void LockUser(int userId, int? lockMinutes = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_LockUser", P("@UserId", userId), P("@LockMinutes", lockMinutes));
        }

        public void UnlockUser(int userId)
        {
            DbHelper.ExecuteProcNonQuery("sp_UnlockUser", P("@UserId", userId));
        }

        /// <summary>
        /// Kiểm tra mật khẩu có từng được dùng trong lịch sử không.
        /// </summary>
        public bool IsPasswordInHistory(int userId, string passwordHash)
        {
            return ToBool(Scalar(
                "SELECT 1 FROM dbo.PasswordHistories WHERE UserId = @u AND PasswordHash = @h",
                P("@u", userId), P("@h", passwordHash)));
        }
    }
}
