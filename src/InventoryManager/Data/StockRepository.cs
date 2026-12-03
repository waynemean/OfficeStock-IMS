using System;
using System.Data;
using System.Data.SQLite;

namespace InventoryManager.Data
{
    public static class StockRepository
    {
        public static double GetBalance(int productId)
        {
            object obj = DbHelper.ExecuteScalar("SELECT Quantity FROM InventoryBalances WHERE ProductId=@id",
                DbHelper.P("@id", productId));
            return obj == null || obj == DBNull.Value ? 0 : Convert.ToDouble(obj);
        }

        private static double GetBalance(SQLiteConnection conn, SQLiteTransaction tran, int productId)
        {
            object obj = DbHelper.ExecuteScalar(conn, tran, "SELECT Quantity FROM InventoryBalances WHERE ProductId=@id",
                DbHelper.P("@id", productId));
            return obj == null || obj == DBNull.Value ? 0 : Convert.ToDouble(obj);
        }

        public static DataTable GetBalances(string keyword)
        {
            string sql = "SELECT p.Id AS '序号',p.Code AS '商品编码',p.Name AS '商品名称',p.Spec AS '规格',p.Unit AS '单位',p.Category AS '分类'," +
                         "IFNULL(b.Quantity,0) AS '当前库存',IFNULL(b.UpdatedAt,'') AS '更新时间' " +
                         "FROM Products p LEFT JOIN InventoryBalances b ON p.Id=b.ProductId WHERE p.Enabled=1";
            SQLiteParameter[] parameters;
            if (!string.IsNullOrEmpty(keyword) && keyword.Trim().Length > 0)
            {
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw OR p.Category LIKE @kw)";
                parameters = new SQLiteParameter[] { DbHelper.P("@kw", "%" + keyword.Trim() + "%") };
            }
            else
            {
                parameters = new SQLiteParameter[0];
            }
            sql += " ORDER BY p.Code LIMIT 1000";
            return DbHelper.Query(sql, parameters);
        }

        public static DataTable GetTransactions(string type, string fromDate, string toDate, string keyword, int limit)
        {
            string sql = "SELECT t.Id AS '序号',p.Code AS '商品编码',p.Name AS '商品名称',p.Unit AS '单位',t.Type AS '类型',t.Quantity AS '数量'," +
                         "t.BeforeQty AS '变动前',t.AfterQty AS '变动后',d.Name AS '领用部门',t.Operator AS '操作人'," +
                         "t.ReferenceNo AS '关联单号',t.Remark AS '备注',t.CreatedAt AS '时间' " +
                         "FROM StockTransactions t JOIN Products p ON t.ProductId=p.Id " +
                         "LEFT JOIN Departments d ON t.DepartmentId=d.Id WHERE 1=1";
            System.Collections.Generic.List<SQLiteParameter> list = new System.Collections.Generic.List<SQLiteParameter>();
            if (type == "入库" || type == "出库" || type == "盘点调整")
            {
                sql += " AND t.Type=@type";
                list.Add(DbHelper.P("@type", type));
            }
            if (!string.IsNullOrEmpty(fromDate) && fromDate.Trim().Length > 0)
            {
                sql += " AND t.CreatedAt>=@from";
                list.Add(DbHelper.P("@from", fromDate.Trim() + " 00:00:00"));
            }
            if (!string.IsNullOrEmpty(toDate) && toDate.Trim().Length > 0)
            {
                sql += " AND t.CreatedAt<=@to";
                list.Add(DbHelper.P("@to", toDate.Trim() + " 23:59:59"));
            }
            if (!string.IsNullOrEmpty(keyword) && keyword.Trim().Length > 0)
            {
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw OR t.ReferenceNo LIKE @kw)";
                list.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
            }
            sql += " ORDER BY t.Id DESC LIMIT " + limit.ToString();
            return DbHelper.Query(sql, list.ToArray());
        }

        public static double StockIn(int productId, double quantity, string operatorName, string remark)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                double after = StockIn(conn, tran, productId, quantity, operatorName, remark, null, 0, null);
                tran.Commit();
                return after;
            }
        }

        public static double StockIn(SQLiteConnection conn, SQLiteTransaction tran, int productId, double quantity,
            string operatorName, string remark, int? supplierId, double unitCost, string referenceNo)
        {
            double before = GetBalance(conn, tran, productId);
            double after = before + quantity;
            WriteTransaction(conn, tran, productId, "入库", quantity, before, after, operatorName, remark,
                supplierId, null, referenceNo);
            WriteBalance(conn, tran, productId, after);
            if (unitCost > 0)
            {
                DbHelper.ExecuteNonQuery(conn, tran, "UPDATE Products SET Cost=@c WHERE Id=@id",
                    DbHelper.P("@c", unitCost), DbHelper.P("@id", productId));
            }
            return after;
        }

        public static double StockOut(int productId, double quantity, string operatorName, string remark)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                double after = StockOut(conn, tran, productId, quantity, operatorName, remark, null, null);
                tran.Commit();
                return after;
            }
        }

        public static double StockOut(SQLiteConnection conn, SQLiteTransaction tran, int productId, double quantity,
            string operatorName, string remark, int? departmentId, string referenceNo)
        {
            double before = GetBalance(conn, tran, productId);
            if (before < quantity)
            {
                throw new InvalidOperationException("库存不足：当前 " + before.ToString("0.##") +
                    "，需要 " + quantity.ToString("0.##"));
            }
            double after = before - quantity;
            WriteTransaction(conn, tran, productId, "出库", quantity, before, after, operatorName, remark,
                null, departmentId, referenceNo);
            WriteBalance(conn, tran, productId, after);
            return after;
        }

        /// <summary>盘点盈亏调整：差额为正表示盘盈入库，为负表示盘亏出库。</summary>
        public static double Adjust(SQLiteConnection conn, SQLiteTransaction tran, int productId, double difference,
            string operatorName, string remark, string referenceNo)
        {
            if (Math.Abs(difference) < 0.000001) return GetBalance(conn, tran, productId);
            double before = GetBalance(conn, tran, productId);
            double after = before + difference;
            if (after < 0) after = 0;
            string type = difference > 0 ? "盘点调整" : "盘点调整";
            WriteTransaction(conn, tran, productId, type, Math.Abs(difference), before, after, operatorName,
                remark, null, null, referenceNo);
            WriteBalance(conn, tran, productId, after);
            return after;
        }

        private static void WriteTransaction(SQLiteConnection conn, SQLiteTransaction tran, int productId, string type,
            double quantity, double before, double after, string operatorName, string remark,
            int? supplierId, int? departmentId, string referenceNo)
        {
            object sid = supplierId.HasValue ? (object)supplierId.Value : DBNull.Value;
            object did = departmentId.HasValue ? (object)departmentId.Value : DBNull.Value;
            object refNo = string.IsNullOrEmpty(referenceNo) ? (object)DBNull.Value : referenceNo;
            DbHelper.ExecuteNonQuery(conn, tran,
                "INSERT INTO StockTransactions(ProductId,Type,Quantity,BeforeQty,AfterQty,Operator,Remark," +
                "SupplierId,DepartmentId,ReferenceNo,CreatedAt) " +
                "VALUES(@pid,@type,@qty,@before,@after,@op,@remark,@sid,@did,@ref,@now)",
                DbHelper.P("@pid", productId), DbHelper.P("@type", type), DbHelper.P("@qty", quantity),
                DbHelper.P("@before", before), DbHelper.P("@after", after), DbHelper.P("@op", operatorName),
                DbHelper.P("@remark", remark), DbHelper.P("@sid", sid), DbHelper.P("@did", did),
                DbHelper.P("@ref", refNo), DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        private static void WriteBalance(SQLiteConnection conn, SQLiteTransaction tran, int productId, double quantity)
        {
            DbHelper.ExecuteNonQuery(conn, tran,
                "INSERT OR REPLACE INTO InventoryBalances(ProductId,Quantity,UpdatedAt) VALUES(@pid,@qty,@now)",
                DbHelper.P("@pid", productId), DbHelper.P("@qty", quantity),
                DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }
    }
}
