using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class MenuConfigRepository
    {
        public static List<MenuShortcut> GetAll()
        {
            DataTable table = DbHelper.Query("SELECT Id,Key,Title,SortOrder,Enabled FROM MenuShortcuts ORDER BY SortOrder,Id");
            List<MenuShortcut> list = new List<MenuShortcut>();
            foreach (DataRow row in table.Rows)
            {
                list.Add(new MenuShortcut
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Key = row["Key"].ToString(),
                    Title = row["Title"].ToString(),
                    SortOrder = Convert.ToInt32(row["SortOrder"]),
                    Enabled = Convert.ToInt32(row["Enabled"]) == 1
                });
            }
            return list;
        }

        public static void Save(List<MenuShortcut> items)
        {
            using (System.Data.SQLite.SQLiteConnection conn = DbHelper.CreateConnection())
            using (System.Data.SQLite.SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    foreach (MenuShortcut item in items)
                    {
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "UPDATE MenuShortcuts SET Title=@t,SortOrder=@s,Enabled=@e WHERE Key=@k",
                            DbHelper.P("@t", item.Title), DbHelper.P("@s", item.SortOrder),
                            DbHelper.P("@e", item.Enabled ? 1 : 0), DbHelper.P("@k", item.Key));
                    }
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }

        public static void ResetDefault()
        {
            string[] keys = { "purchase_in", "issue_out", "stock_query", "stock_warning", "stock_take", "payable", "supplier_reconcile", "dept_consume", "products", "departments", "suppliers", "menu" };
            string[] titles = { "采购入库", "部门领用", "库存查询", "库存预警", "库存盘点", "应付账款", "供应商对账", "部门消耗", "商品档案", "部门档案", "供应商档案", "菜单自定义" };
            using (System.Data.SQLite.SQLiteConnection conn = DbHelper.CreateConnection())
            using (System.Data.SQLite.SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    for (int i = 0; i < keys.Length; i++)
                    {
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "UPDATE MenuShortcuts SET Title=@t,SortOrder=@s,Enabled=1 WHERE Key=@k",
                            DbHelper.P("@t", titles[i]), DbHelper.P("@s", i), DbHelper.P("@k", keys[i]));
                    }
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }
    }
}
