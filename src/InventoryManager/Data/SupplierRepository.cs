using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class SupplierRepository
    {
        public static List<Supplier> GetAll(bool onlyEnabled = false)
        {
            string sql = "SELECT Id,Name,Contact,Phone,Address,Enabled,CreatedAt FROM Suppliers WHERE 1=1";
            if (onlyEnabled) sql += " AND Enabled=1";
            sql += " ORDER BY Id";
            DataTable table = DbHelper.Query(sql);
            List<Supplier> list = new List<Supplier>();
            foreach (DataRow row in table.Rows) list.Add(FromRow(row));
            return list;
        }

        public static Supplier Get(int id)
        {
            DataTable table = DbHelper.Query(
                "SELECT Id,Name,Contact,Phone,Address,Enabled,CreatedAt FROM Suppliers WHERE Id=@id",
                DbHelper.P("@id", id));
            return table.Rows.Count > 0 ? FromRow(table.Rows[0]) : null;
        }

        public static int Insert(Supplier supplier)
        {
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Suppliers(Name,Contact,Phone,Address,Enabled,CreatedAt) VALUES(@n,@c,@p,@a,@e,@t)",
                DbHelper.P("@n", supplier.Name), DbHelper.P("@c", supplier.Contact),
                DbHelper.P("@p", supplier.Phone), DbHelper.P("@a", supplier.Address),
                DbHelper.P("@e", supplier.Enabled ? 1 : 0), DbHelper.P("@t", Now()));
            object value = DbHelper.ExecuteScalar("SELECT last_insert_rowid()");
            return Convert.ToInt32(value);
        }

        public static void Update(Supplier supplier)
        {
            DbHelper.ExecuteNonQuery(
                "UPDATE Suppliers SET Name=@n,Contact=@c,Phone=@p,Address=@a,Enabled=@e WHERE Id=@id",
                DbHelper.P("@n", supplier.Name), DbHelper.P("@c", supplier.Contact),
                DbHelper.P("@p", supplier.Phone), DbHelper.P("@a", supplier.Address),
                DbHelper.P("@e", supplier.Enabled ? 1 : 0), DbHelper.P("@id", supplier.Id));
        }

        public static void SetEnabled(int id, bool enabled)
        {
            DbHelper.ExecuteNonQuery("UPDATE Suppliers SET Enabled=@e WHERE Id=@id",
                DbHelper.P("@e", enabled ? 1 : 0), DbHelper.P("@id", id));
        }

        public static DataTable Search(string keyword)
        {
            string sql = "SELECT Id AS '序号',Name AS '供应商名称',Contact AS '联系人',Phone AS '电话'," +
                "Address AS '地址',CASE WHEN Enabled=1 THEN '启用' ELSE '停用' END AS '状态',CreatedAt AS '创建时间' FROM Suppliers WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(keyword))
                sql += " AND (Name LIKE @kw OR Contact LIKE @kw OR Phone LIKE @kw)";
            sql += " ORDER BY Id";
            return DbHelper.Query(sql, DbHelper.P("@kw", "%" + (keyword ?? "").Trim() + "%"));
        }

        public static bool NameExists(string name, int excludeId)
        {
            object value = DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Suppliers WHERE Name=@n AND Id<>@id",
                DbHelper.P("@n", name), DbHelper.P("@id", excludeId));
            return value != null && Convert.ToInt32(value) > 0;
        }

        /// <summary>检查供应商是否被入库流水或付款记录引用。</summary>
        public static bool IsReferenced(int id)
        {
            object value = DbHelper.ExecuteScalar(
                "SELECT (SELECT COUNT(*) FROM StockTransactions WHERE SupplierId=@id)+" +
                "(SELECT COUNT(*) FROM PaymentRecords WHERE PartyId=@id AND Type='付款')",
                DbHelper.P("@id", id));
            return value != null && Convert.ToInt32(value) > 0;
        }

        public static void Delete(int id)
        {
            DbHelper.ExecuteNonQuery("DELETE FROM Suppliers WHERE Id=@id", DbHelper.P("@id", id));
        }

        public static void EnsureSeed()
        {
            object count = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Suppliers");
            if (count != null && Convert.ToInt32(count) > 0) return;
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Suppliers(Name,Contact,Phone,Address,Enabled,CreatedAt) VALUES('临时供应商','','','',1,@t)",
                DbHelper.P("@t", Now()));
        }

        private static Supplier FromRow(DataRow row)
        {
            return new Supplier
            {
                Id = Convert.ToInt32(row["Id"]),
                Name = row["Name"].ToString(),
                Contact = row["Contact"] == DBNull.Value ? "" : row["Contact"].ToString(),
                Phone = row["Phone"] == DBNull.Value ? "" : row["Phone"].ToString(),
                Address = row["Address"] == DBNull.Value ? "" : row["Address"].ToString(),
                Enabled = Convert.ToInt32(row["Enabled"]) == 1,
                CreatedAt = row["CreatedAt"].ToString()
            };
        }

        private static string Now() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }
    }
}
