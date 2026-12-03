using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class IssueOutService
    {
        public static int Create(int departmentId, List<IssueOutItem> items, string receiver, string remark)
        {
            return Create(departmentId, items, 0, receiver, remark);
        }

        public static int Create(int departmentId, List<IssueOutItem> items, int receiverId, string receiver, string remark)
        {
            if (departmentId <= 0) throw new InvalidOperationException("请选择领用部门。");
            if (string.IsNullOrWhiteSpace(receiver)) throw new InvalidOperationException("请选择领用人，便于追溯责任人。");
            Department dept = DepartmentRepository.Get(departmentId);
            if (dept == null || !dept.Enabled) throw new InvalidOperationException("所选部门不存在或已停用。");
            if (items == null || items.Count == 0) throw new InvalidOperationException("请至少添加一条领用商品。");

            foreach (IssueOutItem item in items)
            {
                if (item.ProductId <= 0) throw new InvalidOperationException("请选择领用商品。");
                if (item.Quantity <= 0) throw new InvalidOperationException("领用数量必须大于 0。");
                double balance = StockRepository.GetBalance(item.ProductId);
                if (balance < item.Quantity)
                    throw new InvalidOperationException(ProductRepository.GetName(item.ProductId) +
                        " 库存不足：当前 " + balance.ToString("0.##") + "，需要 " + item.Quantity.ToString("0.##"));
            }

            double total = 0;
            foreach (IssueOutItem item in items) total += item.Quantity;
            IssueOut doc = new IssueOut
            {
                OutNo = IssueOutRepository.NextOutNo(),
                DepartmentId = departmentId,
                TotalQuantity = total,
                Receiver = receiver.Trim(),
                ReceiverId = receiverId > 0 ? receiverId : (int?)null,
                Remark = remark ?? "",
                Items = items
            };
            int id = IssueOutRepository.Insert(doc, AuthService.CurrentUserName);
            OperationLogRepository.Add(AuthService.CurrentUserName, "部门领用",
                "领用单 " + doc.OutNo + "，部门 " + dept.Name + "，领用人 " + doc.Receiver +
                "，共 " + total.ToString("0.##") + " 件商品");
            return id;
        }

        public static DataTable Search(string keyword, string fromDate, string toDate)
        {
            return IssueOutRepository.Search(keyword, fromDate, toDate);
        }

        public static IssueOut Get(int id)
        {
            return IssueOutRepository.Get(id);
        }

        public static DataTable GetDepartmentConsumption(string fromDate, string toDate)
        {
            string sql =
                "SELECT d.Code AS '部门编码',d.Name AS '部门名称'," +
                "CASE WHEN o.Receiver IS NULL OR o.Receiver='' THEN '未记录' ELSE o.Receiver END AS '领用人'," +
                "p.Code AS '商品编码',p.Name AS '商品名称'," +
                "p.Unit AS '单位',SUM(i.Quantity) AS '领用数量',SUM(i.Quantity*i.UnitCost) AS '领用金额' " +
                "FROM IssueOutItems i JOIN IssueOuts o ON i.OutId=o.Id " +
                "JOIN Departments d ON o.DepartmentId=d.Id " +
                "JOIN Products p ON i.ProductId=p.Id WHERE 1=1";
            List<System.Data.SQLite.SQLiteParameter> ps = new List<System.Data.SQLite.SQLiteParameter>();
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
            sql += " GROUP BY d.Id,o.Receiver,p.Id ORDER BY d.Code,p.Code";
            return DbHelper.Query(sql, ps.ToArray());
        }
    }
}
