using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using InventoryManager.Models;

namespace InventoryManager.Data
{
    public static class FinanceRepository
    {
        public static List<Account> GetAccounts()
        {
            DataTable table = DbHelper.Query("SELECT Id,Name,Remark,Enabled FROM Accounts WHERE Enabled=1 ORDER BY Id");
            List<Account> list = new List<Account>();
            foreach (DataRow row in table.Rows)
            {
                list.Add(new Account
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = row["Name"].ToString(),
                    Remark = row["Remark"] == DBNull.Value ? "" : row["Remark"].ToString(),
                    Enabled = Convert.ToInt32(row["Enabled"]) == 1
                });
            }
            return list;
        }

        public static void InsertPayment(SQLiteConnection conn, SQLiteTransaction tran, string type, int partyId,
            double amount, int? accountId, string referenceNo, string remark)
        {
            object aid = accountId.HasValue ? (object)accountId.Value : DBNull.Value;
            object refNo = string.IsNullOrEmpty(referenceNo) ? (object)DBNull.Value : referenceNo;
            DbHelper.ExecuteNonQuery(conn, tran,
                "INSERT INTO PaymentRecords(Type,PartyId,Amount,AccountId,ReferenceNo,Remark,CreatedAt) " +
                "VALUES(@t,@p,@a,@aid,@ref,@r,@now)",
                DbHelper.P("@t", type), DbHelper.P("@p", partyId), DbHelper.P("@a", amount),
                DbHelper.P("@aid", aid), DbHelper.P("@ref", refNo), DbHelper.P("@r", remark ?? ""),
                DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        /// <summary>应付账款：采购入库金额合计减去已付款金额。</summary>
        public static DataTable GetPayables()
        {
            return DbHelper.Query(
                "SELECT s.Id AS 供应商Id,s.Name AS 供应商,s.Contact AS 联系人,s.Phone AS 电话," +
                "COALESCE(p.PurchaseAmount,0) AS 采购金额,COALESCE(pay.PaidAmount,0) AS 已付款," +
                "COALESCE(p.PurchaseAmount,0)-COALESCE(pay.PaidAmount,0) AS 应付余额 " +
                "FROM Suppliers s " +
                "LEFT JOIN (SELECT t.SupplierId,SUM(t.Quantity*p.Cost) AS PurchaseAmount FROM StockTransactions t " +
                " JOIN Products p ON p.Id=t.ProductId " +
                " WHERE t.Type='入库' AND t.SupplierId IS NOT NULL GROUP BY t.SupplierId) p ON p.SupplierId=s.Id " +
                "LEFT JOIN (SELECT PartyId,SUM(Amount) AS PaidAmount FROM PaymentRecords " +
                " WHERE Type='付款' GROUP BY PartyId) pay ON pay.PartyId=s.Id " +
                "WHERE s.Enabled=1 ORDER BY 应付余额 DESC");
        }

        /// <summary>供应商对账：采购入库与付款流水合并展示。</summary>
        public static DataTable SupplierReconcile(int supplierId, string from, string to)
        {
            string fromDate = string.IsNullOrWhiteSpace(from) ? "2000-01-01" : from.Trim();
            string toDate = string.IsNullOrWhiteSpace(to) ? DateTime.Now.ToString("yyyy-MM-dd") : to.Trim();
            string sql =
                "SELECT t.CreatedAt AS 日期,'采购入库' AS 类型,t.ReferenceNo AS 单号," +
                "p.Name AS 商品,t.Quantity AS 数量,t.Quantity*p.Cost AS 金额 " +
                "FROM StockTransactions t JOIN Products p ON p.Id=t.ProductId " +
                "WHERE t.Type='入库' AND t.SupplierId=@sid AND t.CreatedAt>=@f AND t.CreatedAt<=@t " +
                "UNION ALL " +
                "SELECT r.CreatedAt AS 日期,'付款' AS 类型,r.ReferenceNo AS 单号," +
                "'' AS 商品,0 AS 数量,-r.Amount AS 金额 " +
                "FROM PaymentRecords r WHERE r.Type='付款' AND r.PartyId=@sid " +
                "AND r.CreatedAt>=@f AND r.CreatedAt<=@t " +
                "ORDER BY 日期 DESC";
            return DbHelper.Query(sql,
                DbHelper.P("@sid", supplierId),
                DbHelper.P("@f", fromDate + " 00:00:00"),
                DbHelper.P("@t", toDate + " 23:59:59"));
        }
    }
}
