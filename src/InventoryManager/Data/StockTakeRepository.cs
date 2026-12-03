using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class StockTakeRepository
    {
        /// <summary>新建盘点单，并快照当前系统库存到明细。</summary>
        public static int Create(string operatorName, string remark)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    string no = NextTakeNo(conn, tran);
                    DbHelper.ExecuteNonQuery(conn, tran,
                        "INSERT INTO StockTakes(TakeNo,Operator,Remark,Status,CreatedAt) VALUES(@no,@op,@remark,'进行中',@now)",
                        DbHelper.P("@no", no), DbHelper.P("@op", operatorName),
                        DbHelper.P("@remark", remark ?? ""),
                        DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
                    int id = Convert.ToInt32(DbHelper.ExecuteScalar(conn, tran, "SELECT last_insert_rowid()"));

                    DataTable products = DbHelper.Query(conn, tran,
                        "SELECT p.Id,p.Code,p.Name,p.Unit,IFNULL(b.Quantity,0) AS Qty " +
                        "FROM Products p LEFT JOIN InventoryBalances b ON p.Id=b.ProductId " +
                        "WHERE p.Enabled=1 ORDER BY p.Code");
                    foreach (DataRow row in products.Rows)
                    {
                        double qty = Convert.ToDouble(row["Qty"]);
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "INSERT INTO StockTakeItems(TakeId,ProductId,SystemQty,ActualQty,Difference,Remark) " +
                            "VALUES(@tid,@pid,@sys,@sys,0,'')",
                            DbHelper.P("@tid", id), DbHelper.P("@pid", Convert.ToInt32(row["Id"])),
                            DbHelper.P("@sys", qty));
                    }
                    tran.Commit();
                    return id;
                }
                catch { tran.Rollback(); throw; }
            }
        }

        public static StockTake Get(int id)
        {
            DataTable table = DbHelper.Query(
                "SELECT Id,TakeNo,Operator,Remark,Status,CreatedAt,FinishedAt FROM StockTakes WHERE Id=@id",
                DbHelper.P("@id", id));
            if (table.Rows.Count == 0) return null;
            DataRow row = table.Rows[0];
            return new StockTake
            {
                Id = Convert.ToInt32(row["Id"]),
                TakeNo = row["TakeNo"].ToString(),
                Operator = row["Operator"].ToString(),
                Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString(),
                Status = row["Status"].ToString(),
                CreatedAt = row["CreatedAt"].ToString(),
                FinishedAt = row["FinishedAt"] == DBNull.Value ? "" : row["FinishedAt"].ToString()
            };
        }

        public static List<StockTakeItem> GetItems(int takeId)
        {
            DataTable table = DbHelper.Query(
                "SELECT i.Id,i.TakeId,i.ProductId,p.Code AS ProductCode,p.Name AS ProductName,p.Unit," +
                "i.SystemQty,i.ActualQty,i.Difference,i.Remark " +
                "FROM StockTakeItems i JOIN Products p ON i.ProductId=p.Id WHERE i.TakeId=@tid ORDER BY p.Code",
                DbHelper.P("@tid", takeId));
            List<StockTakeItem> list = new List<StockTakeItem>();
            foreach (DataRow row in table.Rows)
            {
                list.Add(new StockTakeItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    TakeId = Convert.ToInt32(row["TakeId"]),
                    ProductId = Convert.ToInt32(row["ProductId"]),
                    ProductCode = row["ProductCode"].ToString(),
                    ProductName = row["ProductName"].ToString(),
                    Unit = row["Unit"] == DBNull.Value ? "" : row["Unit"].ToString(),
                    SystemQty = Convert.ToDouble(row["SystemQty"]),
                    ActualQty = Convert.ToDouble(row["ActualQty"]),
                    Difference = Convert.ToDouble(row["Difference"]),
                    Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString()
                });
            }
            return list;
        }

        /// <summary>保存盘点实盘数（不调整库存），仅更新明细。</summary>
        public static void SaveItems(int takeId, List<StockTakeItem> items)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    foreach (StockTakeItem item in items)
                    {
                        object stored = DbHelper.ExecuteScalar(conn, tran,
                            "SELECT SystemQty FROM StockTakeItems WHERE Id=@id AND TakeId=@tid",
                            DbHelper.P("@id", item.Id), DbHelper.P("@tid", takeId));
                        double systemQty = stored == null || stored == DBNull.Value ? 0 : Convert.ToDouble(stored);
                        double diff = systemQty - item.ActualQty;
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "UPDATE StockTakeItems SET ActualQty=@a,Difference=@d,Remark=@r WHERE Id=@id AND TakeId=@tid",
                            DbHelper.P("@a", item.ActualQty), DbHelper.P("@d", diff),
                            DbHelper.P("@r", item.Remark ?? ""), DbHelper.P("@id", item.Id),
                            DbHelper.P("@tid", takeId));
                    }
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }

        /// <summary>完成盘点：按差额调整库存并写流水，标记盘点单为已完成。</summary>
        public static void Finish(int takeId, string operatorName)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    StockTake take = Get(takeId);
                    if (take == null) throw new InvalidOperationException("盘点单不存在。");
                    if (take.Status == "已完成") throw new InvalidOperationException("该盘点单已完成，不能重复操作。");

                    List<StockTakeItem> items = GetItems(takeId);
                    foreach (StockTakeItem item in items)
                    {
                        double diff = item.ActualQty - item.SystemQty;
                        if (Math.Abs(diff) > 0.000001)
                        {
                            StockRepository.Adjust(conn, tran, item.ProductId, diff, operatorName,
                                "盘点盈亏 " + take.TakeNo, take.TakeNo);
                        }
                    }
                    DbHelper.ExecuteNonQuery(conn, tran,
                        "UPDATE StockTakes SET Status='已完成',FinishedAt=@now WHERE Id=@id",
                        DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                        DbHelper.P("@id", takeId));
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }

        public static DataTable Search(string keyword, string fromDate, string toDate)
        {
            string sql = "SELECT Id AS '序号',TakeNo AS '盘点单号',Operator AS '操作人',Status AS '状态'," +
                "CreatedAt AS '开始时间',FinishedAt AS '完成时间',Remark AS '备注' FROM StockTakes WHERE 1=1";
            List<SQLiteParameter> ps = new List<SQLiteParameter>();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (TakeNo LIKE @kw OR Remark LIKE @kw)";
                ps.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(fromDate))
            {
                sql += " AND CreatedAt>=@from";
                ps.Add(DbHelper.P("@from", fromDate.Trim() + " 00:00:00"));
            }
            if (!string.IsNullOrWhiteSpace(toDate))
            {
                sql += " AND CreatedAt<=@to";
                ps.Add(DbHelper.P("@to", toDate.Trim() + " 23:59:59"));
            }
            sql += " ORDER BY Id DESC LIMIT 2000";
            return DbHelper.Query(sql, ps.ToArray());
        }

        public static void Delete(int id)
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    StockTake take = Get(id);
                    if (take != null && take.Status == "已完成")
                        throw new InvalidOperationException("已完成的盘点单不能删除。");
                    DbHelper.ExecuteNonQuery(conn, tran, "DELETE FROM StockTakeItems WHERE TakeId=@id", DbHelper.P("@id", id));
                    DbHelper.ExecuteNonQuery(conn, tran, "DELETE FROM StockTakes WHERE Id=@id", DbHelper.P("@id", id));
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }

        private static string NextTakeNo(SQLiteConnection conn, SQLiteTransaction tran)
        {
            string prefix = "PD" + DateTime.Now.ToString("yyyyMMdd") + "-";
            object value = DbHelper.ExecuteScalar(conn, tran,
                "SELECT TakeNo FROM StockTakes WHERE TakeNo LIKE @p ORDER BY TakeNo DESC LIMIT 1",
                DbHelper.P("@p", prefix + "%"));
            int seq = 1;
            if (value != null && value != DBNull.Value)
            {
                string tail = value.ToString().Substring(prefix.Length);
                int parsed;
                if (int.TryParse(tail, out parsed)) seq = parsed + 1;
            }
            return prefix + seq.ToString("000");
        }
    }
}
