using System.Collections.Generic;
using System.Data.SqlClient;
using JamAlPOS.Data;
using JamAlPOS.Models;
using JamAlPOS.Security;

namespace JamAlPOS.Services
{
    public class UserService
    {
        public List<User> GetAll()
        {
            var dt = Db.QuerySql(
                @"SELECT u.UserId, u.Username, u.FullName, u.RoleId, r.RoleName, u.IsActive
                  FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
                  ORDER BY u.Username;");
            var list = new List<User>();
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new User
                {
                    UserId = (int)r["UserId"],
                    Username = (string)r["Username"],
                    FullName = (string)r["FullName"],
                    RoleId = (int)r["RoleId"],
                    RoleName = (string)r["RoleName"],
                    IsActive = (bool)r["IsActive"]
                });
            return list;
        }

        public List<KeyValuePair<int, string>> GetRoles()
        {
            var list = new List<KeyValuePair<int, string>>();
            var dt = Db.QuerySql("SELECT RoleId, RoleName FROM dbo.Roles ORDER BY RoleId;");
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new KeyValuePair<int, string>((int)r["RoleId"], (string)r["RoleName"]));
            return list;
        }

        public int Create(string username, string password, string fullName, int roleId)
        {
            var salt = PasswordHasher.NewSalt();
            var hash = PasswordHasher.Hash(salt, password);
            var dt = Db.QuerySql(
                @"INSERT dbo.Users (Username, PasswordHash, Salt, FullName, RoleId, IsActive)
                  VALUES (@u, @h, @s, @f, @r, 1);
                  SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;",
                new SqlParameter("@u", username),
                new SqlParameter("@h", hash),
                new SqlParameter("@s", salt),
                new SqlParameter("@f", fullName),
                new SqlParameter("@r", roleId));
            return (int)dt.Rows[0]["Id"];
        }

        public void SetActive(int userId, bool active) =>
            Db.Exec("UPDATE dbo.Users SET IsActive = @A WHERE UserId = @U;",
                new SqlParameter("@A", active), new SqlParameter("@U", userId));

        public void ChangePassword(int userId, string newPassword)
        {
            var salt = PasswordHasher.NewSalt();
            var hash = PasswordHasher.Hash(salt, newPassword);
            Db.Exec("UPDATE dbo.Users SET PasswordHash = @H, Salt = @S WHERE UserId = @U;",
                new SqlParameter("@H", hash),
                new SqlParameter("@S", salt),
                new SqlParameter("@U", userId));
        }
    }
}