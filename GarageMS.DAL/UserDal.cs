using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using GarageMS.Common.Data;
using GarageMS.DTO;

namespace GarageMS.DAL
{
    /// <summary>
    /// UserDal - Người dùng, vai trò, quyền, phân quyền.
    /// </summary>
    public class UserDal : BaseRepository
    {
        // ==================== USERS ====================

        public List<UserAccount> GetAllUsers(string keyword = null)
        {
            return QueryList<UserAccount>(
                @"SELECT u.*, r.Name AS RoleName, r.Code AS RoleCode
                  FROM dbo.Users u JOIN dbo.Roles r ON r.Id = u.RoleId
                  WHERE (@kw IS NULL OR u.Username LIKE '%' + @kw + '%'
                         OR u.FullName LIKE '%' + @kw + '%'
                         OR u.Email LIKE '%' + @kw + '%' OR u.Phone LIKE '%' + @kw + '%')
                  ORDER BY u.Id",
                P("@kw", string.IsNullOrEmpty(keyword) ? null : keyword));
        }

        public bool CheckDuplicate(string username, string email, string phone, int excludeId = 0)
        {
            return ToBool(Scalar(
                @"SELECT 1 FROM dbo.Users
                  WHERE Id <> @id AND (Username = @u OR Email = @e OR (@p IS NOT NULL AND Phone = @p))",
                P("@id", excludeId), P("@u", username), P("@e", email), P("@p", phone)));
        }

        public int CreateUser(string username, string passwordHash, string fullName, string email,
                              string phone, int roleId, int? employeeId, int? customerId)
        {
            var dt = Query(
                @"INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, Phone, RoleId, EmployeeId, CustomerId, IsActive, IsLocked)
                  OUTPUT INSERTED.Id
                  VALUES (@u, @h, @f, @e, @p, @r, @emp, @cus, 1, 0)",
                P("@u", username), P("@h", passwordHash), P("@f", fullName), P("@e", email),
                P("@p", phone), P("@r", roleId), P("@emp", employeeId), P("@cus", customerId));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0][0] : 0;
        }

        public void UpdateUser(int id, string fullName, string email, string phone, int roleId,
                               int? employeeId, int? customerId, bool isActive, string updatedBy)
        {
            Execute(
                @"UPDATE dbo.Users SET FullName=@f, Email=@e, Phone=@p, RoleId=@r,
                   EmployeeId=@emp, CustomerId=@cus, IsActive=@act, UpdatedAt=GETDATE(), UpdatedBy=@ub
                  WHERE Id=@id",
                P("@id", id), P("@f", fullName), P("@e", email), P("@p", phone), P("@r", roleId),
                P("@emp", employeeId), P("@cus", customerId), P("@act", isActive), P("@ub", updatedBy));
        }

        public void DeleteUser(int id)
        {
            Execute("DELETE FROM dbo.Users WHERE Id=@id", P("@id", id));
        }

        public void LockUser(int id, int? lockMinutes = null)
        {
            DbHelper.ExecuteProcNonQuery("sp_LockUser", P("@UserId", id), P("@LockMinutes", lockMinutes));
        }

        public void UnlockUser(int id)
        {
            DbHelper.ExecuteProcNonQuery("sp_UnlockUser", P("@UserId", id));
        }

        // ==================== ROLES ====================

        public List<Role> GetAllRoles()
        {
            return QueryList<Role>("SELECT * FROM dbo.Roles ORDER BY Id");
        }

        public Role GetRoleByCode(string code)
        {
            return QuerySingle<Role>("SELECT * FROM dbo.Roles WHERE Code=@c", P("@c", code));
        }

        public int CreateRole(string code, string name, string description)
        {
            var dt = Query(
                "INSERT INTO dbo.Roles (Code, Name, Description, IsSystem) OUTPUT INSERTED.Id VALUES (@c, @n, @d, 0)",
                P("@c", code), P("@n", name), P("@d", description));
            return dt.Rows.Count > 0 ? (int)dt.Rows[0][0] : 0;
        }

        public void UpdateRole(int id, string name, string description, bool isActive)
        {
            Execute("UPDATE dbo.Roles SET Name=@n, Description=@d, IsActive=@a WHERE Id=@id",
                P("@id", id), P("@n", name), P("@d", description), P("@a", isActive));
        }

        public void DeleteRole(int id)
        {
            Execute("DELETE FROM dbo.Roles WHERE Id=@id AND IsSystem=0", P("@id", id));
        }

        // ==================== PERMISSIONS ====================

        public List<Permission> GetAllPermissions()
        {
            return QueryList<Permission>("SELECT * FROM dbo.Permissions ORDER BY Module, Id");
        }

        public List<Permission> GetPermissionsByRole(int roleId)
        {
            return QueryList<Permission>(
                @"SELECT p.*, CASE WHEN rp.Id IS NULL THEN 0 ELSE 1 END AS Granted
                  FROM dbo.Permissions p
                  LEFT JOIN dbo.RolePermissions rp ON rp.PermissionId = p.Id AND rp.RoleId = @rid
                  ORDER BY p.Module, p.Id",
                P("@rid", roleId));
        }

        public void SetRolePermission(int roleId, int permissionId, bool grant)
        {
            DbHelper.ExecuteProcNonQuery("sp_SetRolePermission",
                P("@RoleId", roleId), P("@PermissionId", permissionId), P("@Grant", grant));
        }

        public void ClearRolePermissions(int roleId)
        {
            Execute("DELETE FROM dbo.RolePermissions WHERE RoleId=@rid", P("@rid", roleId));
        }

        /// <summary>
        /// Lấy danh sách mã quyền của người dùng.
        /// </summary>
        public List<string> GetPermissionCodesByUser(int userId)
        {
            var dt = DbHelper.ExecuteProcDataTable("sp_GetPermissionsByUser", P("@UserId", userId));
            var result = new List<string>();
            foreach (System.Data.DataRow r in dt.Rows)
                result.Add(ToStr(r["Code"]));
            return result;
        }
    }
}
