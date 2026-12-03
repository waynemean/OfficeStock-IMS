using System;
using System.Data.SQLite;
using InventoryManager.Common;
using InventoryManager.Data;

namespace InventoryManager.Services
{
    public static class StockService
    {
        public static double StockIn(int productId, double quantity, string remark)
        {
            if (productId <= 0) throw new InvalidOperationException("请选择商品。");
            if (quantity <= 0) throw new InvalidOperationException("入库数量必须大于 0。");
            string name = ProductRepository.GetName(productId);
            double after = StockRepository.StockIn(productId, quantity, AuthService.CurrentUserName, remark);
            OperationLogRepository.Add(AuthService.CurrentUserName, "入库",
                name + " 数量 " + quantity.ToString("0.##") + "，结存 " + after.ToString("0.##"));
            return after;
        }

        public static double PurchaseIn(int productId, double quantity, double unitCost, int supplierId, string remark)
        {
            if (productId <= 0) throw new InvalidOperationException("请选择商品。");
            if (quantity <= 0) throw new InvalidOperationException("入库数量必须大于 0。");
            if (unitCost < 0) throw new InvalidOperationException("进价不能为负数。");
            if (supplierId <= 0) throw new InvalidOperationException("请选择供应商。");
            string name = ProductRepository.GetName(productId);

            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    double after = StockRepository.StockIn(conn, tran, productId, quantity,
                        AuthService.CurrentUserName, remark, supplierId, unitCost, null);
                    OperationLogRepository.Add(conn, tran, AuthService.CurrentUserName, "采购入库",
                        name + " 数量 " + quantity.ToString("0.##") + "，成本 " + unitCost.ToString("0.##") +
                        "，结存 " + after.ToString("0.##"));
                    tran.Commit();
                    return after;
                }
                catch { tran.Rollback(); throw; }
            }
        }

        public static double StockOut(int productId, double quantity, string remark)
        {
            if (productId <= 0) throw new InvalidOperationException("请选择商品。");
            if (quantity <= 0) throw new InvalidOperationException("出库数量必须大于 0。");
            string name = ProductRepository.GetName(productId);
            double after = StockRepository.StockOut(productId, quantity, AuthService.CurrentUserName, remark);
            OperationLogRepository.Add(AuthService.CurrentUserName, "出库",
                name + " 数量 " + quantity.ToString("0.##") + "，结存 " + after.ToString("0.##"));
            return after;
        }
    }
}
