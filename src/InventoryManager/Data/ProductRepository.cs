using System;
using System.Data;
using System.Data.SQLite;

namespace InventoryManager.Data
{
    public static class ProductRepository
    {
        public static DataTable Search(string keyword)
        {
            string sql = "SELECT Id AS '序号',Code AS '商品编码',Name AS '商品名称',Spec AS '规格',Unit AS '单位'," +
                "Category AS '分类',CAST(Cost AS REAL) AS '成本价',CAST(Price AS REAL) AS '售价'," +
                "CAST(WarningStock AS REAL) AS '预警值',Enabled AS '启用',CreatedAt AS '创建时间' FROM Products WHERE 1=1";
            SQLiteParameter[] parameters;
            if (!string.IsNullOrEmpty(keyword) && keyword.Trim().Length > 0)
            {
                sql += " AND (Code LIKE @kw OR Name LIKE @kw OR Category LIKE @kw)";
                parameters = new SQLiteParameter[] { DbHelper.P("@kw", "%" + keyword.Trim() + "%") };
            }
            else
            {
                parameters = new SQLiteParameter[0];
            }
            sql += " ORDER BY Code LIMIT 1000";
            return DbHelper.Query(sql, parameters);
        }

        /// <summary>查询低库存商品：库存小于等于预警值，含未设置库存余额的商品。</summary>
        public static DataTable GetLowStock()
        {
            string sql =
                "SELECT p.Id AS '序号',p.Code AS '商品编码',p.Name AS '商品名称',p.Spec AS '规格',p.Unit AS '单位'," +
                "IFNULL(b.Quantity,0) AS '当前库存',p.WarningStock AS '预警值'," +
                "CAST(p.WarningStock-IFNULL(b.Quantity,0) AS REAL) AS '缺口'," +
                "CASE WHEN IFNULL(b.Quantity,0)<=0 THEN '缺货' ELSE '偏低' END AS '状态' " +
                "FROM Products p LEFT JOIN InventoryBalances b ON b.ProductId=p.Id " +
                "WHERE p.Enabled=1 AND IFNULL(b.Quantity,0)<=p.WarningStock " +
                "ORDER BY 缺口 DESC,p.Code";
            return DbHelper.Query(sql);
        }

        public static int CountLowStock()
        {
            object value = DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Products p LEFT JOIN InventoryBalances b ON b.ProductId=p.Id " +
                "WHERE p.Enabled=1 AND IFNULL(b.Quantity,0)<=p.WarningStock");
            return value == null ? 0 : Convert.ToInt32(value);
        }

        public static double GetWarningStock(int productId)
        {
            object obj = DbHelper.ExecuteScalar("SELECT WarningStock FROM Products WHERE Id=@id", DbHelper.P("@id", productId));
            return obj == null || obj == DBNull.Value ? 0 : Convert.ToDouble(obj);
        }

        public static DataTable GetLookup()
        {
            return DbHelper.Query("SELECT Id,Code,Name,Spec,Unit FROM Products WHERE Enabled=1 ORDER BY Code");
        }

        public static DataTable SearchForSelector(string keyword)
        {
            string sql =
                "SELECT p.Id,p.Code,p.Name,p.Spec,p.Unit,p.Cost,p.ImagePath,IFNULL(b.Quantity,0) AS Stock " +
                "FROM Products p LEFT JOIN InventoryBalances b ON b.ProductId=p.Id WHERE p.Enabled=1";
            SQLiteParameter[] parameters;
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw OR p.Spec LIKE @kw)";
                parameters = new SQLiteParameter[] { DbHelper.P("@kw", "%" + keyword.Trim() + "%") };
            }
            else
            {
                parameters = new SQLiteParameter[0];
            }
            sql += " ORDER BY p.Code LIMIT 500";
            return DbHelper.Query(sql, parameters);
        }

        public static double GetCost(int productId)
        {
            object obj = DbHelper.ExecuteScalar("SELECT Cost FROM Products WHERE Id=@id", DbHelper.P("@id", productId));
            return obj == null || obj == DBNull.Value ? 0 : Convert.ToDouble(obj);
        }

        public static double GetPrice(int productId)
        {
            object obj = DbHelper.ExecuteScalar("SELECT Price FROM Products WHERE Id=@id", DbHelper.P("@id", productId));
            return obj == null || obj == DBNull.Value ? 0 : Convert.ToDouble(obj);
        }

        public static bool CodeExists(string code, int excludeId)
        {
            object obj = DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Products WHERE Code=@code AND Id<>@id",
                DbHelper.P("@code", code), DbHelper.P("@id", excludeId));
            return obj != null && Convert.ToInt32(obj) > 0;
        }

        public static int Insert(string code, string name, string spec, string unit, string category)
        {
            return Insert(code, name, spec, unit, category, 0, 0, 0, null);
        }

        public static int Insert(string code, string name, string spec, string unit, string category,
            double cost, double price, double warningStock, string imagePath)
        {
            DbHelper.ExecuteNonQuery(
                "INSERT INTO Products(Code,Name,Spec,Unit,Category,Cost,Price,WarningStock,ImagePath,Enabled,CreatedAt) " +
                "VALUES(@code,@name,@spec,@unit,@cat,@cost,@price,@warn,@img,1,@now)",
                DbHelper.P("@code", code), DbHelper.P("@name", name), DbHelper.P("@spec", spec),
                DbHelper.P("@unit", unit), DbHelper.P("@cat", category),
                DbHelper.P("@cost", cost), DbHelper.P("@price", price), DbHelper.P("@warn", warningStock),
                DbHelper.P("@img", imagePath),
                DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            return Convert.ToInt32(DbHelper.ExecuteScalar("SELECT last_insert_rowid()"));
        }

        public static int Update(int id, string code, string name, string spec, string unit, string category)
        {
            return Update(id, code, name, spec, unit, category, 0, 0, 0, null);
        }

        public static int Update(int id, string code, string name, string spec, string unit, string category,
            double cost, double price, double warningStock, string imagePath)
        {
            return DbHelper.ExecuteNonQuery(
                "UPDATE Products SET Code=@code,Name=@name,Spec=@spec,Unit=@unit,Category=@cat," +
                "Cost=@cost,Price=@price,WarningStock=@warn,ImagePath=@img WHERE Id=@id",
                DbHelper.P("@code", code), DbHelper.P("@name", name), DbHelper.P("@spec", spec),
                DbHelper.P("@unit", unit), DbHelper.P("@cat", category),
                DbHelper.P("@cost", cost), DbHelper.P("@price", price), DbHelper.P("@warn", warningStock),
                DbHelper.P("@img", imagePath), DbHelper.P("@id", id));
        }

        public static int SetEnabled(int id, bool enabled)
        {
            return DbHelper.ExecuteNonQuery("UPDATE Products SET Enabled=@enabled WHERE Id=@id",
                DbHelper.P("@enabled", enabled ? 1 : 0), DbHelper.P("@id", id));
        }

        public static string GetName(int id)
        {
            object obj = DbHelper.ExecuteScalar("SELECT Name FROM Products WHERE Id=@id", DbHelper.P("@id", id));
            return obj == null ? string.Empty : Convert.ToString(obj);
        }
    }
}
