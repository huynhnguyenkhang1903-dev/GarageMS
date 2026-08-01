using System;

namespace GarageMS.DTO
{
    // ============ VAI TRÒ ============
    public class Role : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsSystem { get; set; }
        public bool IsActive { get; set; }
    }

    // ============ QUYỀN ============
    public class Permission : BaseDto
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Module { get; set; }
        public string Description { get; set; }
        public bool Granted { get; set; }
    }

    // ============ TÀI KHOẢN NGƯỜI DÙNG ============
    public class UserAccount : BaseDto
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string RoleCode { get; set; }
        public int? EmployeeId { get; set; }
        public int? CustomerId { get; set; }
        public string AvatarPath { get; set; }
        public bool IsActive { get; set; }
        public bool IsLocked { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockoutEnd { get; set; }
        public bool MustChangePassword { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
    }

    // ============ PHÂN QUYỀN VAI TRÒ ============
    public class RolePermission : BaseDto
    {
        public int RoleId { get; set; }
        public int PermissionId { get; set; }
    }

    // ============ PHIÊN ĐĂNG NHẬP ============
    public class UserSession : BaseDto
    {
        public int UserId { get; set; }
        public string SessionToken { get; set; }
        public DateTime? LoginAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string IpAddress { get; set; }
        public string Device { get; set; }
        public DateTime? LogoutAt { get; set; }
    }

    // ============ MÃ OTP ============
    public class Otp : BaseDto
    {
        public int? UserId { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string OtpCode { get; set; }
        public string Purpose { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsUsed { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UsedAt { get; set; }
    }

    // ============ THÔNG TIN ĐĂNG NHẬP ============
    public class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public UserAccount User { get; set; }
    }
}
