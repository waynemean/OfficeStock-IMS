using System;
using System.Collections.Generic;
using System.Data;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class StockTakeService
    {
        public static int Create(string remark)
        {
            int id = StockTakeRepository.Create(AuthService.CurrentUserName, remark);
            StockTake take = StockTakeRepository.Get(id);
            OperationLogRepository.Add(AuthService.CurrentUserName, "新建盘点",
                "盘点单 " + (take == null ? id.ToString() : take.TakeNo));
            return id;
        }

        public static List<StockTakeItem> GetItems(int takeId)
        {
            return StockTakeRepository.GetItems(takeId);
        }

        public static StockTake Get(int id)
        {
            return StockTakeRepository.Get(id);
        }

        public static void SaveItems(int takeId, List<StockTakeItem> items)
        {
            StockTake take = StockTakeRepository.Get(takeId);
            if (take == null) throw new InvalidOperationException("盘点单不存在。");
            if (take.Status == "已完成") throw new InvalidOperationException("已完成的盘点单不能修改。");
            StockTakeRepository.SaveItems(takeId, items);
            OperationLogRepository.Add(AuthService.CurrentUserName, "保存盘点", "盘点单 " + take.TakeNo);
        }

        public static void Finish(int takeId)
        {
            StockTakeRepository.Finish(takeId, AuthService.CurrentUserName);
            StockTake take = StockTakeRepository.Get(takeId);
            OperationLogRepository.Add(AuthService.CurrentUserName, "完成盘点",
                "盘点单 " + (take == null ? takeId.ToString() : take.TakeNo) + "，库存已按盈亏调整");
        }

        public static DataTable Search(string keyword, string fromDate, string toDate)
        {
            return StockTakeRepository.Search(keyword, fromDate, toDate);
        }

        public static DataTable GetDifferenceReport(int takeId)
        {
            List<StockTakeItem> items = StockTakeRepository.GetItems(takeId);
            DataTable table = new DataTable();
            table.Columns.Add("商品编码", typeof(string));
            table.Columns.Add("商品名称", typeof(string));
            table.Columns.Add("单位", typeof(string));
            table.Columns.Add("账面数量", typeof(double));
            table.Columns.Add("实盘数量", typeof(double));
            table.Columns.Add("差异", typeof(double));
            table.Columns.Add("备注", typeof(string));
            foreach (StockTakeItem item in items)
            {
                table.Rows.Add(item.ProductCode, item.ProductName, item.Unit,
                    item.SystemQty, item.ActualQty, item.Difference, item.Remark);
            }
            return table;
        }
    }
}
