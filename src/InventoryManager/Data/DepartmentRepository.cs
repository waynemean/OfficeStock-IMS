using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class DepartmentRepository
    {
        public static List<Department> GetAll(bool onlyEnabled = false)
        {
            string sql = "SELECT Id,Code,Name,Contact,Phone,Remark,Enabled,CreatedAt FROM Departments WHERE 1=1";
            if (onlyEnabled) sql += " AND Enabled=1";
            sql += " ORDER BY Code";
            DataTable table = DbHelper.Query(sql);
            List<Department> list = new List<Department>();
            foreach (DataRow row in table.Rows) list.Add(FromRow(row));
            return list;
        }

        public static Department Get(int id)
        {
            DataTable table = DbHelper.Query(
                "SELECT Id,Code,Name,Contact,Phone,Remark,Enabled,CreatedAt FROM Departments WHERE Id=@id",
                DbHelper.P("@id", id));
            return table.Rows.Count > 0 ? FromRow(table.Rows[0]) : null;
        }

        public static string GetName(int id)
        {
            object value = DbHelper.ExecuteScalar("SELECT Name FROM Departments WHERE Id=@id", DbHelper.P("@id", id));
            return value == null || value == DBNull.Value ? "" : value.ToString();
        }

        public static int Insert(Department department)
        {
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Departments(Code,Name,Contact,Phone,Remark,Enabled,CreatedAt) VALUES(@c,@n,@ct,@p,@r,@e,@t)",
                DbHelper.P("@c", department.Code), DbHelper.P("@n", department.Name),
                DbHelper.P("@ct", department.Contact), DbHelper.P("@p", department.Phone),
                DbHelper.P("@r", department.Remark), DbHelper.P("@e", department.Enabled ? 1 : 0),
                DbHelper.P("@t", Now()));
            return Convert.ToInt32(DbHelper.ExecuteScalar("SELECT last_insert_rowid()"));
        }

        public static void Update(Department department)
        {
            DbHelper.ExecuteNonQuery(
                "UPDATE Departments SET Code=@c,Name=@n,Contact=@ct,Phone=@p,Remark=@r,Enabled=@e WHERE Id=@id",
                DbHelper.P("@c", department.Code), DbHelper.P("@n", department.Name),
                DbHelper.P("@ct", department.Contact), DbHelper.P("@p", department.Phone),
                DbHelper.P("@r", department.Remark), DbHelper.P("@e", department.Enabled ? 1 : 0),
                DbHelper.P("@id", department.Id));
        }

        public static void SetEnabled(int id, bool enabled)
        {
            DbHelper.ExecuteNonQuery("UPDATE Departments SET Enabled=@e WHERE Id=@id",
                DbHelper.P("@e", enabled ? 1 : 0), DbHelper.P("@id", id));
        }

        public static DataTable Search(string keyword)
        {
            string sql = "SELECT Id AS '序号',Code AS '科室编码',Name AS '科室名称',Contact AS '联系人'," +
                "Phone AS '电话',Remark AS '备注',CASE WHEN Enabled=1 THEN '启用' ELSE '停用' END AS '状态'," +
                "CreatedAt AS '创建时间' FROM Departments WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(keyword))
                sql += " AND (Code LIKE @kw OR Name LIKE @kw OR Contact LIKE @kw)";
            sql += " ORDER BY Code";
            return DbHelper.Query(sql, DbHelper.P("@kw", "%" + (keyword ?? "").Trim() + "%"));
        }

        public static bool CodeExists(string code, int excludeId)
        {
            object value = DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Departments WHERE Code=@c AND Id<>@id",
                DbHelper.P("@c", code), DbHelper.P("@id", excludeId));
            return value != null && Convert.ToInt32(value) > 0;
        }

        public static bool IsReferenced(int id)
        {
            object value = DbHelper.ExecuteScalar(
                "SELECT (SELECT COUNT(*) FROM IssueOuts WHERE DepartmentId=@id)+" +
                "(SELECT COUNT(*) FROM StockTransactions WHERE DepartmentId=@id)",
                DbHelper.P("@id", id));
            return value != null && Convert.ToInt32(value) > 0;
        }

        public static void Delete(int id)
        {
            DbHelper.ExecuteNonQuery("DELETE FROM Departments WHERE Id=@id", DbHelper.P("@id", id));
        }

        public static void EnsureSeed()
        {
            object count = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Departments");
            if (count != null && Convert.ToInt32(count) > 0) return;
            string now = Now();
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Departments(Code,Name,Contact,Phone,Remark,Enabled,CreatedAt) VALUES('D001','行政办公室','','','',1,@t)",
                DbHelper.P("@t", now));
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Departments(Code,Name,Contact,Phone,Remark,Enabled,CreatedAt) VALUES('D002','医务科','','','',1,@t)",
                DbHelper.P("@t", now));
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Departments(Code,Name,Contact,Phone,Remark,Enabled,CreatedAt) VALUES('D003','护理部','','','',1,@t)",
                DbHelper.P("@t", now));
        }

        private static Department FromRow(DataRow row)
        {
            return new Department
            {
                Id = Convert.ToInt32(row["Id"]),
                Code = row["Code"].ToString(),
                Name = row["Name"].ToString(),
                Contact = row["Contact"] == DBNull.Value ? "" : row["Contact"].ToString(),
                Phone = row["Phone"] == DBNull.Value ? "" : row["Phone"].ToString(),
                Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString(),
                Enabled = Convert.ToInt32(row["Enabled"]) == 1,
                CreatedAt = row["CreatedAt"].ToString()
            };
        }

        private static string Now() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }
    }
}
