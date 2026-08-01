using System.Collections.Generic;
using System.Linq;
using GarageMS.Common;
using GarageMS.Common.Data;
using GarageMS.Common.Security;
using GarageMS.Common.Validation;
using GarageMS.DAL;
using GarageMS.DTO;

namespace GarageMS.BUS
{
    /// <summary>
    /// UserService - Nghiệp vụ tài khoản người dùng, vai trò, phân quyền.
    /// </summary>
    public class UserService
    {
        private readonly UserDal _dal = new UserDal();

        public List<UserAccount> GetUsers(string keyword = null) => _dal.GetAllUsers(keyword);

        public OperationResult SaveUser(UserAccount u, string password = null)
        {
            if (string.IsNullOrWhiteSpace(u.Username) || u.Username.Trim().Length < 4)
                return OperationResult.Fail("Tên đăng nhập phải có ít nhất 4 ký tự.");
            if (!Validator.IsEmail(u.Email))
                return OperationResult.Fail("Email không hợp lệ.");

            try
            {
                if (_dal.CheckDuplicate(u.Username.Trim(), u.Email.Trim(), u.Phone, u.Id))
                    return OperationResult.Fail("Tên đăng nhập / Email / Số điện thoại đã được sử dụng.");

                if (u.Id == 0)
                {
                    if (string.IsNullOrEmpty(password))
                        password = BcryptHasher.GenerateRandomPassword();
                    if (!BcryptHasher.IsStrongPassword(password, out var pwdErr))
                        return OperationResult.Fail(pwdErr);
                    var id = _dal.CreateUser(u.Username.Trim(), BcryptHasher.Hash(password), u.FullName,
                        u.Email.Trim(), u.Phone, u.RoleId, u.EmployeeId, u.CustomerId);
                    return OperationResult.Ok("Tạo tài khoản thành công." + (password != null ? " Mật khẩu tạm: " + password : ""), id);
                }
                else
                {
                    _dal.UpdateUser(u.Id, u.FullName, u.Email.Trim(), u.Phone, u.RoleId,
                        u.EmployeeId, u.CustomerId, u.IsActive, SessionContext.CurrentUsername);
                    return OperationResult.Ok("Cập nhật tài khoản thành công.", u.Id);
                }
            }
            catch (System.Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        public OperationResult DeleteUser(int id)
        {
            if (id == SessionContext.CurrentUserId)
                return OperationResult.Fail("Không thể xóa tài khoản đang đăng nhập.");
            try
            {
                _dal.DeleteUser(id);
                return OperationResult.Ok("Đã xóa tài khoản.");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult LockUser(int id, int? minutes = null)
        {
            try { _dal.LockUser(id, minutes); return OperationResult.Ok("Đã khóa tài khoản."); }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult UnlockUser(int id)
        {
            try { _dal.UnlockUser(id); return OperationResult.Ok("Đã mở khóa tài khoản."); }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== VAI TRÒ ====================

        public List<Role> GetRoles() => _dal.GetAllRoles();

        public OperationResult SaveRole(Role r)
        {
            if (string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name))
                return OperationResult.Fail("Mã và tên vai trò là bắt buộc.");
            try
            {
                if (r.Id == 0)
                {
                    var id = _dal.CreateRole(r.Code.Trim().ToUpper(), r.Name.Trim(), r.Description);
                    return OperationResult.Ok("Tạo vai trò thành công.", id);
                }
                _dal.UpdateRole(r.Id, r.Name.Trim(), r.Description, r.IsActive);
                return OperationResult.Ok("Cập nhật vai trò thành công.", r.Id);
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult DeleteRole(int id)
        {
            try { _dal.DeleteRole(id); return OperationResult.Ok("Đã xóa vai trò."); }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        // ==================== QUYỀN ====================

        public List<Permission> GetPermissions() => _dal.GetAllPermissions();

        public List<Permission> GetPermissionsByRole(int roleId) => _dal.GetPermissionsByRole(roleId);

        public OperationResult SetRolePermission(int roleId, int permissionId, bool grant)
        {
            try
            {
                _dal.SetRolePermission(roleId, permissionId, grant);
                return OperationResult.Ok();
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult SaveRolePermissions(int roleId, List<int> grantedPermissionIds)
        {
            try
            {
                _dal.ClearRolePermissions(roleId);
                foreach (var pid in grantedPermissionIds)
                    _dal.SetRolePermission(roleId, pid, true);
                return OperationResult.Ok("Đã lưu phân quyền cho vai trò " + roleId + ".");
            }
            catch (System.Exception ex) { return OperationResult.Fail(ex.Message); }
        }
    }
}
