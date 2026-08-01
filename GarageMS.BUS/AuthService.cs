using System;
using System.Net;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.Common.Net;
using GarageMS.Common.Security;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// AuthService - Nghiệp vụ xác thực: đăng nhập, đăng ký, OTP, đổi mật khẩu.
    /// </summary>
    public class AuthService
    {
        private readonly AuthDal _dal = new AuthDal();
        private readonly SystemDal _system = new SystemDal();
        private readonly UserDal _userDal = new UserDal();

        /// <summary>
        /// Đăng nhập. Trả về kết quả kèm thông tin người dùng.
        /// </summary>
        public LoginResult Login(string identifier, string password, string device = null)
        {
            if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
                return new LoginResult { Success = false, Message = "Vui lòng nhập tên đăng nhập và mật khẩu." };

            var user = _dal.GetUserByIdentifier(identifier.Trim());
            if (user == null)
                return new LoginResult { Success = false, Message = "Tên đăng nhập hoặc mật khẩu không đúng." };

            // Kiểm tra khóa
            if (user.IsLocked)
            {
                if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.Now)
                    return new LoginResult { Success = false, Message = "Tài khoản đang bị khóa. Thử lại sau " + user.LockoutEnd.Value.ToString("HH:mm") + "." };
                if (user.LockoutEnd.HasValue && user.LockoutEnd <= DateTime.Now)
                    _dal.UnlockUser(user.Id);
                else
                    return new LoginResult { Success = false, Message = "Tài khoản đã bị khóa. Liên hệ quản trị viên." };
            }

            if (!user.IsActive)
                return new LoginResult { Success = false, Message = "Tài khoản đã bị vô hiệu hóa." };

            // Kiểm tra mật khẩu
            if (!BcryptHasher.Verify(password, user.PasswordHash))
            {
                var result = _dal.LoginFailed(user.Id);
                var remain = result.FailedCount >= 5 ? " Tài khoản đã bị khóa tạm thời." : " Còn " + (5 - result.FailedCount) + " lần thử.";
                return new LoginResult { Success = false, Message = "Tên đăng nhập hoặc mật khẩu không đúng." + remain };
            }

            // Thành công: tạo session + tải quyền
            var token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            var expiresAt = DateTime.Now.AddHours(12);
            _dal.LoginSuccess(user.Id, token, expiresAt, GetLocalIp(), device);

            SessionContext.CurrentUserId = user.Id;
            SessionContext.CurrentUsername = user.Username;
            SessionContext.CurrentFullName = user.FullName;
            SessionContext.CurrentRoleName = user.RoleName;
            SessionContext.CurrentRoleCode = user.RoleCode;
            SessionContext.CurrentEmployeeId = user.EmployeeId;
            SessionContext.CurrentCustomerId = user.CustomerId;
            SessionContext.SessionToken = token;
            SessionContext.MustChangePassword = user.MustChangePassword;

            var perms = _userDal.GetPermissionCodesByUser(user.Id);
            SessionContext.SetPermissions(perms);

            _system.CreateNotification(user.Id, "Đăng nhập thành công",
                "Chào mừng " + user.FullName + " trở lại với hệ thống GARA MS.", "INFO");

            return new LoginResult { Success = true, Message = "Đăng nhập thành công.", User = user };
        }

        /// <summary>
        /// Đăng ký tài khoản khách hàng.
        /// </summary>
        public OperationResult Register(string username, string password, string confirmPassword,
                                        string fullName, string email, string phone)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 4)
                return OperationResult.Fail("Tên đăng nhập phải có ít nhất 4 ký tự.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(username, "^[a-zA-Z0-9_.]+$"))
                return OperationResult.Fail("Tên đăng nhập chỉ gồm chữ, số, dấu chấm, gạch dưới.");
            if (!BcryptHasher.IsStrongPassword(password, out var pwdErr))
                return OperationResult.Fail(pwdErr);
            if (password != confirmPassword)
                return OperationResult.Fail("Mật khẩu xác nhận không khớp.");
            if (string.IsNullOrWhiteSpace(fullName))
                return OperationResult.Fail("Vui lòng nhập họ tên.");
            if (!Validator.IsEmail(email))
                return OperationResult.Fail("Email không hợp lệ.");

            try
            {
                var id = _dal.Register(username.Trim(), BcryptHasher.Hash(password),
                    fullName.Trim(), email.Trim(), phone, RoleCodes.Customer, null, null);
                return OperationResult.Ok("Đăng ký tài khoản thành công.", id);
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        /// <summary>
        /// Gửi OTP qua email để đặt lại mật khẩu.
        /// </summary>
        public OperationResult SendResetOtp(string email)
        {
            var user = _dal.GetUserByEmail(email?.Trim());
            if (user == null)
                return OperationResult.Fail("Không tìm thấy tài khoản với email này.");
            if (!user.IsActive || user.IsLocked)
                return OperationResult.Fail("Tài khoản không hoạt động. Liên hệ quản trị viên.");

            var otp = OtpGenerator.Generate(6);
            _dal.SaveOtp(user.Id, user.Email, null, otp, "RESET_PASSWORD", 10);

            var smtp = ReadSmtpSettings();
            if (smtp.User == null)
                return OperationResult.Fail("Hệ thống chưa cấu hình SMTP để gửi email.");

            var ok = EmailService.Send(smtp, user.Email, "Mã OTP đặt lại mật khẩu - GARA MS",
                EmailService.BuildOtpEmail(user.FullName, otp, "RESET_PASSWORD"), out var err);
            return ok ? OperationResult.Ok("Đã gửi mã OTP đến " + user.Email + ".") : OperationResult.Fail("Gửi email thất bại: " + err);
        }

        /// <summary>
        /// Xác thực OTP và đặt mật khẩu mới.
        /// </summary>
        public OperationResult ResetPassword(string email, string otpCode, string newPassword, string confirmPassword)
        {
            if (!BcryptHasher.IsStrongPassword(newPassword, out var pwdErr))
                return OperationResult.Fail(pwdErr);
            if (newPassword != confirmPassword)
                return OperationResult.Fail("Mật khẩu xác nhận không khớp.");

            var userId = _dal.VerifyOtp(email?.Trim(), otpCode?.Trim(), "RESET_PASSWORD");
            if (!userId.HasValue)
                return OperationResult.Fail("Mã OTP không hợp lệ hoặc đã hết hạn.");

            try
            {
                _dal.ChangePassword(userId.Value, BcryptHasher.Hash(newPassword), false);
                _dal.UnlockUser(userId.Value);
                return OperationResult.Ok("Đặt lại mật khẩu thành công. Bạn có thể đăng nhập ngay.");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        /// <summary>
        /// Đổi mật khẩu khi đã đăng nhập (kiểm tra mật khẩu cũ + lịch sử).
        /// </summary>
        public OperationResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (!SessionContext.IsLoggedIn)
                return OperationResult.Fail("Chưa đăng nhập.");
            if (!BcryptHasher.IsStrongPassword(newPassword, out var pwdErr))
                return OperationResult.Fail(pwdErr);
            if (newPassword != confirmPassword)
                return OperationResult.Fail("Mật khẩu xác nhận không khớp.");

            var user = _dal.GetUserById(SessionContext.CurrentUserId.Value);
            if (user == null)
                return OperationResult.Fail("Không tìm thấy tài khoản.");

            if (!BcryptHasher.Verify(oldPassword, user.PasswordHash))
                return OperationResult.Fail("Mật khẩu hiện tại không đúng.");

            try
            {
                _dal.ChangePassword(user.Id, BcryptHasher.Hash(newPassword), true);
                SessionContext.MustChangePassword = false;
                _system.CreateNotification(user.Id, "Đổi mật khẩu", "Mật khẩu của bạn đã được thay đổi thành công.", "WARN");
                return OperationResult.Ok("Đổi mật khẩu thành công.");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        /// <summary>
        /// Đăng xuất.
        /// </summary>
        public void Logout()
        {
            if (SessionContext.CurrentUserId.HasValue)
                _system.CreateNotification(SessionContext.CurrentUserId, "Đăng xuất",
                    "Phiên làm việc đã kết thúc.", "INFO");
            SessionContext.Reset();
        }

        // ==================== HỖ TRỢ ====================

        private EmailService.SmtpSettings ReadSmtpSettings()
        {
            var cfg = _system.GetConfigDictionary();
            return new EmailService.SmtpSettings
            {
                Host = Get(cfg, "SmtpHost", "smtp.gmail.com"),
                Port = int.TryParse(Get(cfg, "SmtpPort", "587"), out var p) ? p : 587,
                EnableSsl = Get(cfg, "SmtpSsl", "true").Equals("true", StringComparison.OrdinalIgnoreCase),
                User = Get(cfg, "SmtpUser", null),
                Pass = Get(cfg, "SmtpPass", null)
            };
        }

        private static string Get(System.Collections.Generic.Dictionary<string, string> cfg, string key, string def)
        {
            return cfg != null && cfg.ContainsKey(key) && !string.IsNullOrEmpty(cfg[key]) ? cfg[key] : def;
        }

        private static string GetLocalIp()
        {
            try
            {
                using (var client = new System.Net.Sockets.TcpClient("8.8.8.8", 80))
                    return ((System.Net.IPEndPoint)client.Client.LocalEndPoint).Address.ToString();
            }
            catch
            {
                return "127.0.0.1";
            }
        }
    }
}
