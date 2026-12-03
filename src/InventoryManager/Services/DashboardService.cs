using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class DashboardService
    {
        /// <summary>近 N 天部门领用数量趋势。</summary>
        public static DataTable GetTrend(int days)
        {
            if (days <= 0) days = 7;
            string sql =
                "SELECT substr(CreatedAt,1,10) AS 日期,SUM(TotalQuantity) AS 领用数量 " +
                "FROM IssueOuts WHERE CreatedAt>=@from " +
                "GROUP BY substr(CreatedAt,1,10) ORDER BY 日期";
            string from = DateTime.Now.AddDays(-days + 1).ToString("yyyy-MM-dd");
            return DbHelper.Query(sql, DbHelper.P("@from", from + " 00:00:00"));
        }

        public static DataTable GetKpi()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            string month = DateTime.Now.ToString("yyyy-MM") + "-01";
            string sql =
                "SELECT " +
                "(SELECT COUNT(*) FROM IssueOuts WHERE substr(CreatedAt,1,10)=@t) AS 今日领用笔数," +
                "(SELECT COALESCE(SUM(TotalQuantity),0) FROM IssueOuts WHERE substr(CreatedAt,1,10)=@t) AS 今日领用数量," +
                "(SELECT COALESCE(SUM(TotalQuantity),0) FROM IssueOuts WHERE CreatedAt>=@m) AS 本月领用数量," +
                "(SELECT COALESCE(SUM(应付余额),0) FROM (" +
                " SELECT COALESCE(p.PurchaseAmount,0)-COALESCE(pay.PaidAmount,0) AS 应付余额 FROM Suppliers s" +
                " LEFT JOIN (SELECT t.SupplierId,SUM(t.Quantity*p.Cost) AS PurchaseAmount FROM StockTransactions t" +
                " JOIN Products p ON p.Id=t.ProductId" +
                " WHERE t.Type='入库' AND t.SupplierId IS NOT NULL GROUP BY t.SupplierId) p ON p.SupplierId=s.Id" +
                " LEFT JOIN (SELECT PartyId,SUM(Amount) AS PaidAmount FROM PaymentRecords WHERE Type='付款' GROUP BY PartyId) pay ON pay.PartyId=s.Id" +
                " WHERE s.Enabled=1)) AS 应付余额," +
                "(SELECT COUNT(*) FROM Products WHERE Enabled=1) AS 商品种类," +
                "(SELECT COALESCE(SUM(Quantity),0) FROM InventoryBalances) AS 库存总量," +
                "(SELECT COUNT(*) FROM Products p LEFT JOIN InventoryBalances b ON b.ProductId=p.Id " +
                " WHERE p.Enabled=1 AND IFNULL(b.Quantity,0)<=" +
                " (CASE WHEN p.WarningStock>0 THEN p.WarningStock ELSE @global END)) AS 低库存种类," +
                "(SELECT COUNT(*) FROM Departments WHERE Enabled=1) AS 部门数量";
            return DbHelper.Query(sql, DbHelper.P("@t", today), DbHelper.P("@m", month + " 00:00:00"),
                DbHelper.P("@global", StockWarningSettings.GlobalWarningStock));
        }

        public static List<MenuShortcut> GetShortcuts()
        {
            return MenuConfigRepository.GetAll();
        }
    }
}
