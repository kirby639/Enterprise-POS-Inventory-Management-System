using System;
using System.Data.SqlClient;
using JamAlPOS.Data;
using JamAlPOS.Models;
using JamAlPOS.Security;

namespace JamAlPOS.Services
{
    public class AuthService
    {
        public User Login(string username, string password)
        {
            var dt = Db.Query("usp_Login", new SqlParameter("@Username", username));
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            if (!Convert.ToBoolean(r["IsActive"])) return null;

            var salt = (string)r["Salt"];
            var stored = (string)r["PasswordHash"];
            if (!string.Equals(PasswordHasher.Hash(salt, password), stored, StringComparison.OrdinalIgnoreCase))
                return null;

            var user = new User
            {
                UserId = (int)r["UserId"],
                Username = (string)r["Username"],
                FullName = (string)r["FullName"],
                RoleId = (int)r["RoleId"],
                RoleName = (string)r["RoleName"],
                IsActive = true
            };
            Db.Query("usp_User_TouchLogin", new SqlParameter("@UserId", user.UserId));
            return user;
        }
    }
}