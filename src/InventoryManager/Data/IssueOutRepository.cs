using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class IssueOutRepository
    {
        public static int Insert(IssueOut outDoc, string operatorName)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    DbHelper.ExecuteNonQuery(conn, tran,
                        "INSERT INTO IssueOuts(OutNo,DepartmentId,TotalQuantity,Operator,Receiver,ReceiverId,Remark,CreatedAt) " +
                        "VALUES(@no,@did,@total,@op,@receiver,@rid,@remark,@now)",
                        DbHelper.P("@no", outDoc.OutNo), DbHelper.P("@did", outDoc.DepartmentId),
                        DbHelper.P("@total", outDoc.TotalQuantity), DbHelper.P("@op", operatorName),
                        DbHelper.P("@receiver", outDoc.Receiver ?? ""),
                        DbHelper.P("@rid", outDoc.ReceiverId.HasValue ? (object)outDoc.ReceiverId.Value : DBNull.Value),
                        DbHelper.P("@remark", outDoc.Remark ?? ""), DbHelper.P("@now", now));
                    int id = Convert.ToInt32(DbHelper.ExecuteScalar(conn, tran, "SELECT last_insert_rowid()"));

                    foreach (IssueOutItem item in outDoc.Items)
                    {
                        double cost = ProductRepository.GetCost(item.ProductId);
                        string flowRemark = "部门领用 " + outDoc.OutNo + "（领用人：" +
                            (string.IsNullOrEmpty(outDoc.Receiver) ? "未记录" : outDoc.Receiver) + "）";
                        double after = StockRepository.StockOut(conn, tran, item.ProductId, item.Quantity,
                            operatorName, flowRemark, outDoc.DepartmentId, outDoc.OutNo);
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "INSERT INTO IssueOutItems(OutId,ProductId,Quantity,UnitCost) VALUES(@oid,@pid,@qty,@cost)",
                            DbHelper.P("@oid", id), DbHelper.P("@pid", item.ProductId),
                            DbHelper.P("@qty", item.Quantity), DbHelper.P("@cost", cost));
                    }
                    tran.Commit();
                    return id;
                }
                catch { tran.Rollback(); throw; }
            }
        }

        public static IssueOut Get(int id)
        {
            DataTable table = DbHelper.Query(
                "SELECT o.Id,o.OutNo,o.DepartmentId,d.Name AS DepartmentName,o.TotalQuantity,o.Operator,o.Receiver,o.ReceiverId,o.Remark,o.CreatedAt " +
                "FROM IssueOuts o LEFT JOIN Departments d ON o.DepartmentId=d.Id WHERE o.Id=@id",
                DbHelper.P("@id", id));
            if (table.Rows.Count == 0) return null;
            DataRow row = table.Rows[0];
            IssueOut doc = new IssueOut
            {
                Id = Convert.ToInt32(row["Id"]),
                OutNo = row["OutNo"].ToString(),
                DepartmentId = Convert.ToInt32(row["DepartmentId"]),
                DepartmentName = row["DepartmentName"] == DBNull.Value ? "" : row["DepartmentName"].ToString(),
                TotalQuantity = Convert.ToDouble(row["TotalQuantity"]),
                Operator = row["Operator"].ToString(),
                Receiver = row.Table.Columns.Contains("Receiver") && row["Receiver"] != DBNull.Value
                    ? row["Receiver"].ToString() : "",
                ReceiverId = row.Table.Columns.Contains("ReceiverId") && row["ReceiverId"] != DBNull.Value
                    ? Convert.ToInt32(row["ReceiverId"]) : (int?)null,
                Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString(),
                CreatedAt = row["CreatedAt"].ToString()
            };
            doc.Items = GetItems(id);
            return doc;
        }

        public static List<IssueOutItem> GetItems(int outId)
        {
            DataTable table = DbHelper.Query(
                "SELECT i.Id,i.OutId,i.ProductId,p.Code AS Code,p.Name AS ProductName,p.Spec AS Spec," +
                "p.Unit,i.Quantity,i.UnitCost " +
                "FROM IssueOutItems i JOIN Products p ON i.ProductId=p.Id WHERE i.OutId=@oid ORDER BY i.Id",
                DbHelper.P("@oid", outId));
            List<IssueOutItem> list = new List<IssueOutItem>();
            foreach (DataRow row in table.Rows)
            {
                list.Add(new IssueOutItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    OutId = Convert.ToInt32(row["OutId"]),
                    ProductId = Convert.ToInt32(row["ProductId"]),
                    Code = row["Code"] == DBNull.Value ? "" : row["Code"].ToString(),
                    ProductName = row["ProductName"].ToString(),
                    Spec = row["Spec"] == DBNull.Value ? "" : row["Spec"].ToString(),
                    Unit = row["Unit"] == DBNull.Value ? "" : row["Unit"].ToString(),
                    Quantity = Convert.ToDouble(row["Quantity"]),
                    UnitCost = Convert.ToDouble(row["UnitCost"])
                });
            }
            return list;
        }

        public static DataTable Search(string keyword, string fromDate, string toDate)
        {
            string sql = "SELECT o.Id AS '序号',o.OutNo AS '领用单号',d.Name AS '领用部门'," +
                "CASE WHEN o.Receiver IS NULL OR o.Receiver='' THEN '未记录' ELSE o.Receiver END AS '领用人'," +
                "o.TotalQuantity AS '数量合计',o.Operator AS '操作人',o.Remark AS '备注',o.CreatedAt AS '时间' " +
                "FROM IssueOuts o LEFT JOIN Departments d ON o.DepartmentId=d.Id WHERE 1=1";
            List<SQLiteParameter> ps = new List<SQLiteParameter>();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (o.OutNo LIKE @kw OR d.Name LIKE @kw OR o.Receiver LIKE @kw)";
                ps.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(fromDate))
            {
                sql += " AND o.CreatedAt>=@from";
                ps.Add(DbHelper.P("@from", fromDate.Trim() + " 00:00:00"));
            }
            if (!string.IsNullOrWhiteSpace(toDate))
            {
                sql += " AND o.CreatedAt<=@to";
                ps.Add(DbHelper.P("@to", toDate.Trim() + " 23:59:59"));
            }
            sql += " ORDER BY o.Id DESC LIMIT 2000";
            return DbHelper.Query(sql, ps.ToArray());
        }

        public static string NextOutNo()
        {
            string prefix = "LY" + DateTime.Now.ToString("yyyyMMdd") + "-";
            object value = DbHelper.ExecuteScalar(
                "SELECT OutNo FROM IssueOuts WHERE OutNo LIKE @p ORDER BY OutNo DESC LIMIT 1",
                DbHelper.P("@p", prefix + "%"));
            int seq = 1;
            if (value != null && value != DBNull.Value)
            {
                string last = value.ToString();
                string tail = last.Substring(prefix.Length);
                int parsed;
                if (int.TryParse(tail, out parsed)) seq = parsed + 1;
            }
            return prefix + seq.ToString("000");
        }

        public static void Delete(int id)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    DbHelper.ExecuteNonQuery(conn, tran, "DELETE FROM IssueOutItems WHERE OutId=@id", DbHelper.P("@id", id));
                    DbHelper.ExecuteNonQuery(conn, tran, "DELETE FROM IssueOuts WHERE Id=@id", DbHelper.P("@id", id));
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }
    }
}
