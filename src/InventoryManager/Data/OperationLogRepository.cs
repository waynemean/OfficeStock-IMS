using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;

namespace InventoryManager.Data
{
    public static class OperationLogRepository
    {
        public static void Add(string userName, string action, string detail)
        {
            DbHelper.ExecuteNonQuery(
                "INSERT INTO OperationLogs(UserName,Action,Detail,CreatedAt) VALUES(@user,@action,@detail,@now)",
                DbHelper.P("@user", userName), DbHelper.P("@action", action), DbHelper.P("@detail", detail),
                DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        public static void Add(SQLiteConnection conn, SQLiteTransaction tran, string userName, string action, string detail)
        {
            DbHelper.ExecuteNonQuery(conn, tran,
                "INSERT INTO OperationLogs(UserName,Action,Detail,CreatedAt) VALUES(@user,@action,@detail,@now)",
                DbHelper.P("@user", userName), DbHelper.P("@action", action), DbHelper.P("@detail", detail),
                DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        public static DataTable Search(string fromDate, string toDate, string keyword, int limit)
        {
            string sql = "SELECT Id AS '序号',UserName AS '用户',Action AS '操作',Detail AS '详情',CreatedAt AS '时间' FROM OperationLogs WHERE 1=1";
            List<SQLiteParameter> list = new List<SQLiteParameter>();
            if (!string.IsNullOrEmpty(fromDate) && fromDate.Trim().Length > 0)
            {
                sql += " AND CreatedAt>=@from";
                list.Add(DbHelper.P("@from", fromDate.Trim() + " 00:00:00"));
            }
            if (!string.IsNullOrEmpty(toDate) && toDate.Trim().Length > 0)
            {
                sql += " AND CreatedAt<=@to";
                list.Add(DbHelper.P("@to", toDate.Trim() + " 23:59:59"));
            }
            if (!string.IsNullOrEmpty(keyword) && keyword.Trim().Length > 0)
            {
                sql += " AND (UserName LIKE @kw OR Action LIKE @kw OR Detail LIKE @kw)";
                list.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
            }
            sql += " ORDER BY Id DESC LIMIT " + limit.ToString();
            return DbHelper.Query(sql, list.ToArray());
        }
    }
}
