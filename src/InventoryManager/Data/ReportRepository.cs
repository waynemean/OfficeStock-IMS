using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;

namespace InventoryManager.Data
{
    public static class ReportRepository
    {
        public static DataTable GetLedger(string keyword)
        {
            string sql = "SELECT p.Code AS '商品编码',p.Name AS '商品名称',p.Category AS '分类',p.Unit AS '单位'," +
                         "IFNULL(b.Quantity,0) AS '当前库存',IFNULL(b.UpdatedAt,'') AS '更新时间' " +
                         "FROM Products p LEFT JOIN InventoryBalances b ON p.Id=b.ProductId WHERE 1=1";
            SQLiteParameter[] parameters;
            if (!string.IsNullOrEmpty(keyword) && keyword.Trim().Length > 0)
            {
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw)";
                parameters = new SQLiteParameter[] { DbHelper.P("@kw", "%" + keyword.Trim() + "%") };
            }
            else
            {
                parameters = new SQLiteParameter[0];
            }
            sql += " ORDER BY p.Code";
            return DbHelper.Query(sql, parameters);
        }

        public static DataTable GetSummary(string fromDate, string toDate)
        {
            string sql = "SELECT p.Code AS '商品编码',p.Name AS '商品名称',p.Category AS '分类',p.Unit AS '单位'," +
                         "IFNULL(SUM(CASE WHEN t.Type='入库' THEN t.Quantity ELSE 0 END),0) AS '入库数量'," +
                         "IFNULL(SUM(CASE WHEN t.Type='出库' THEN t.Quantity ELSE 0 END),0) AS '出库数量'," +
                         "IFNULL(SUM(CASE WHEN t.Type='盘点调整' THEN t.AfterQty-t.BeforeQty ELSE 0 END),0) AS '盘点调整'," +
                         "IFNULL(SUM(t.AfterQty-t.BeforeQty),0) AS '净变动' " +
                         "FROM Products p LEFT JOIN StockTransactions t ON p.Id=t.ProductId";
            List<SQLiteParameter> list = new List<SQLiteParameter>();
            string joinFilter = "";
            if (!string.IsNullOrEmpty(fromDate) && fromDate.Trim().Length > 0)
            {
                joinFilter += " AND t.CreatedAt>=@from";
                list.Add(DbHelper.P("@from", fromDate.Trim() + " 00:00:00"));
            }
            if (!string.IsNullOrEmpty(toDate) && toDate.Trim().Length > 0)
            {
                joinFilter += " AND t.CreatedAt<=@to";
                list.Add(DbHelper.P("@to", toDate.Trim() + " 23:59:59"));
            }
            sql = sql + joinFilter + " GROUP BY p.Id,p.Code,p.Name,p.Category,p.Unit ORDER BY p.Code";
            return DbHelper.Query(sql, list.ToArray());
        }

        public static DataTable GetFlow(string fromDate, string toDate, string keyword)
        {
            string sql = "SELECT t.CreatedAt AS '时间',p.Code AS '商品编码',p.Name AS '商品名称',t.Type AS '类型'," +
                         "t.Quantity AS '数量',t.BeforeQty AS '变动前',t.AfterQty AS '变动后',t.Operator AS '操作人',t.Remark AS '备注' " +
                         "FROM StockTransactions t JOIN Products p ON t.ProductId=p.Id WHERE 1=1";
            List<SQLiteParameter> list = new List<SQLiteParameter>();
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
                sql += " AND (p.Code LIKE @kw OR p.Name LIKE @kw)";
                list.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
            }
            sql += " ORDER BY t.Id DESC LIMIT 5000";
            return DbHelper.Query(sql, list.ToArray());
        }
    }
}
