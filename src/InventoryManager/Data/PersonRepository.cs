using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class PersonRepository
    {
        private const string Columns = "p.Id,p.Code,p.Name,p.DepartmentId,d.Name AS DepartmentName,p.Phone,p.Remark,p.Enabled,p.CreatedAt";
        private const string FromJoin = " FROM People p LEFT JOIN Departments d ON p.DepartmentId=d.Id";

        public static List<Person> GetAll(bool onlyEnabled = false)
        {
            string sql = "SELECT " + Columns + FromJoin + " WHERE 1=1";
            if (onlyEnabled) sql += " AND p.Enabled=1";
            sql += " ORDER BY p.Code";
            DataTable table = DbHelper.Query(sql);
            List<Person> list = new List<Person>();
            foreach (DataRow row in table.Rows) list.Add(FromRow(row));
            return list;
        }

        public static Person Get(int id)
        {
            DataTable table = DbHelper.Query("SELECT " + Columns + FromJoin + " WHERE p.Id=@id", DbHelper.P("@id", id));
            return table.Rows.Count > 0 ? FromRow(table.Rows[0]) : null;
        }

        public static string GetName(int id)
        {
            object value = DbHelper.ExecuteScalar("SELECT Name FROM People WHERE Id=@id", DbHelper.P("@id", id));
            return value == null || value == DBNull.Value ? "" : value.ToString();
        }

        public static int Insert(Person person)
        {
            DbHelper.ExecuteNonQuery(
                "INSERT INTO People(Code,Name,DepartmentId,Phone,Remark,Enabled,CreatedAt) VALUES(@c,@n,@d,@p,@r,@e,@t)",
                DbHelper.P("@c", person.Code), DbHelper.P("@n", person.Name),
                DbHelper.P("@d", person.DepartmentId > 0 ? (object)person.DepartmentId : DBNull.Value),
                DbHelper.P("@p", person.Phone ?? ""), DbHelper.P("@r", person.Remark ?? ""),
                DbHelper.P("@e", person.Enabled ? 1 : 0), DbHelper.P("@t", Now()));
            return Convert.ToInt32(DbHelper.ExecuteScalar("SELECT last_insert_rowid()"));
        }

        public static void Update(Person person)
        {
            DbHelper.ExecuteNonQuery(
                "UPDATE People SET Code=@c,Name=@n,DepartmentId=@d,Phone=@p,Remark=@r,Enabled=@e WHERE Id=@id",
                DbHelper.P("@c", person.Code), DbHelper.P("@n", person.Name),
                DbHelper.P("@d", person.DepartmentId > 0 ? (object)person.DepartmentId : DBNull.Value),
                DbHelper.P("@p", person.Phone ?? ""), DbHelper.P("@r", person.Remark ?? ""),
                DbHelper.P("@e", person.Enabled ? 1 : 0), DbHelper.P("@id", person.Id));
        }

        public static void SetEnabled(int id, bool enabled)
        {
            DbHelper.ExecuteNonQuery("UPDATE People SET Enabled=@e WHERE Id=@id",
                DbHelper.P("@e", enabled ? 1 : 0), DbHelper.P("@id", id));
        }

        public static DataTable Search(string keyword)
        {
            string sql = "SELECT p.Id AS '序号',p.Code AS '工号',p.Name AS '姓名',d.Name AS '所属部门'," +
                "p.Phone AS '电话',p.Remark AS '备注',CASE WHEN p.Enabled=1 THEN '启用' ELSE '停用' END AS '状态'," +
                "p.CreatedAt AS '创建时间'" + FromJoin + " WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(keyword))
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw OR d.Name LIKE @kw OR p.Phone LIKE @kw)";
            sql += " ORDER BY p.Code";
            return DbHelper.Query(sql, DbHelper.P("@kw", "%" + (keyword ?? "").Trim() + "%"));
        }

        public static bool CodeExists(string code, int excludeId)
        {
            object value = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM People WHERE Code=@c AND Id<>@id",
                DbHelper.P("@c", code), DbHelper.P("@id", excludeId));
            return value != null && Convert.ToInt32(value) > 0;
        }

        public static bool IsReferenced(int id)
        {
            object value = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM IssueOuts WHERE ReceiverId=@id", DbHelper.P("@id", id));
            return value != null && Convert.ToInt32(value) > 0;
        }

        public static void Delete(int id)
        {
            DbHelper.ExecuteNonQuery("DELETE FROM People WHERE Id=@id", DbHelper.P("@id", id));
        }

        private static Person FromRow(DataRow row)
        {
            return new Person
            {
                Id = Convert.ToInt32(row["Id"]),
                Code = row["Code"].ToString(),
                Name = row["Name"].ToString(),
                DepartmentId = row["DepartmentId"] == DBNull.Value ? 0 : Convert.ToInt32(row["DepartmentId"]),
                DepartmentName = row["DepartmentName"] == DBNull.Value ? "" : row["DepartmentName"].ToString(),
                Phone = row["Phone"] == DBNull.Value ? "" : row["Phone"].ToString(),
                Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString(),
                Enabled = Convert.ToInt32(row["Enabled"]) == 1,
                CreatedAt = row["CreatedAt"].ToString()
            };
        }

        private static string Now() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }
    }
}
