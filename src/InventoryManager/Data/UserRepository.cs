using System;
using System.Data;
using InventoryManager.Common;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class UserRepository
    {
        public static UserAccount Authenticate(string userName, string password)
        {
            DataTable table = DbHelper.Query(
                "SELECT Id,UserName,Role,PasswordHash,Salt,Enabled,MustChangePassword FROM Users WHERE UserName=@name AND Enabled=1",
                DbHelper.P("@name", userName));
            if (table.Rows.Count == 0)
            {
                return null;
            }
            DataRow row = table.Rows[0];
            string hash = Convert.ToString(row["PasswordHash"]);
            string salt = Convert.ToString(row["Salt"]);
            if (!PasswordHelper.Verify(password, salt, hash))
            {
                return null;
            }
            UserAccount user = new UserAccount();
            user.Id = Convert.ToInt32(row["Id"]);
            user.UserName = Convert.ToString(row["UserName"]);
            user.Role = Convert.ToString(row["Role"]);
            user.PasswordHash = hash;
            user.Salt = salt;
            user.Enabled = true;
            user.MustChangePassword = Convert.ToInt32(row["MustChangePassword"]) == 1;
            return user;
        }

        public static DataTable GetAll()
        {
            return DbHelper.Query("SELECT Id AS '序号',UserName AS '账号',Role AS '角色',Enabled AS '启用',MustChangePassword AS '需改密',CreatedAt AS '创建时间' FROM Users ORDER BY Id");
        }

        public static bool UserNameExists(string userName, int excludeId)
        {
            object obj = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE UserName=@name AND Id<>@id",
                DbHelper.P("@name", userName), DbHelper.P("@id", excludeId));
            return obj != null && Convert.ToInt32(obj) > 0;
        }

        public static int Insert(string userName, string role, string password)
        {
            string salt = PasswordHelper.CreateSalt();
            string hash = PasswordHelper.Hash(password, salt);
            return DbHelper.ExecuteNonQuery(
                "INSERT INTO Users(UserName,Role,PasswordHash,Salt,Enabled,MustChangePassword,CreatedAt) " +
                "VALUES(@name,@role,@hash,@salt,1,1,@now)",
                DbHelper.P("@name", userName), DbHelper.P("@role", role), DbHelper.P("@hash", hash),
                DbHelper.P("@salt", salt), DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        public static int SetEnabled(int id, bool enabled)
        {
            return DbHelper.ExecuteNonQuery("UPDATE Users SET Enabled=@enabled WHERE Id=@id",
                DbHelper.P("@enabled", enabled ? 1 : 0), DbHelper.P("@id", id));
        }

        public static int SetRole(int id, string role)
        {
            return DbHelper.ExecuteNonQuery("UPDATE Users SET Role=@role WHERE Id=@id",
                DbHelper.P("@role", role), DbHelper.P("@id", id));
        }

        public static int ResetPassword(int id, string password)
        {
            string salt = PasswordHelper.CreateSalt();
            return DbHelper.ExecuteNonQuery(
                "UPDATE Users SET PasswordHash=@hash,Salt=@salt,MustChangePassword=1 WHERE Id=@id",
                DbHelper.P("@hash", PasswordHelper.Hash(password, salt)), DbHelper.P("@salt", salt), DbHelper.P("@id", id));
        }

        public static int UpdatePassword(int id, string newPassword)
        {
            string salt = PasswordHelper.CreateSalt();
            return DbHelper.ExecuteNonQuery(
                "UPDATE Users SET PasswordHash=@hash,Salt=@salt,MustChangePassword=0 WHERE Id=@id",
                DbHelper.P("@hash", PasswordHelper.Hash(newPassword, salt)), DbHelper.P("@salt", salt), DbHelper.P("@id", id));
        }

        public static int ChangePassword(int id, string oldPassword, string newPassword)
        {
            UserAccount user = null;
            DataTable table = DbHelper.Query("SELECT PasswordHash,Salt FROM Users WHERE Id=@id", DbHelper.P("@id", id));
            if (table.Rows.Count > 0)
            {
                user = new UserAccount();
                user.PasswordHash = Convert.ToString(table.Rows[0]["PasswordHash"]);
                user.Salt = Convert.ToString(table.Rows[0]["Salt"]);
            }
            if (user == null || !PasswordHelper.Verify(oldPassword, user.Salt, user.PasswordHash))
            {
                throw new InvalidOperationException("原密码不正确。");
            }
            string salt = PasswordHelper.CreateSalt();
            int result = DbHelper.ExecuteNonQuery(
                "UPDATE Users SET PasswordHash=@hash,Salt=@salt,MustChangePassword=0 WHERE Id=@id",
                DbHelper.P("@hash", PasswordHelper.Hash(newPassword, salt)), DbHelper.P("@salt", salt), DbHelper.P("@id", id));
            return result;
        }
    }
}
