using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class FinanceService
    {
        public static List<Account> GetAccounts() { return FinanceRepository.GetAccounts(); }

        public static DataTable GetPayables() { return FinanceRepository.GetPayables(); }

        public static List<Supplier> GetSupplierLookup() { return SupplierRepository.GetAll(true); }

        public static DataTable SupplierReconcile(int supplierId, string from, string to)
        { return FinanceRepository.SupplierReconcile(supplierId, from, to); }

        public static void RecordPayable(double amount, int supplierId, int? accountId, string remark)
        {
            if (amount <= 0) throw new InvalidOperationException("金额必须大于 0。");
            if (supplierId <= 0) throw new InvalidOperationException("请选择供应商。");
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            using (SQLiteTransaction tran = conn.BeginTransaction())
            {
                try
                {
                    FinanceRepository.InsertPayment(conn, tran, "付款", supplierId, amount, accountId, null, remark);
                    OperationLogRepository.Add(conn, tran, AuthService.CurrentUserName, "付款登记",
                        "供应商 ID " + supplierId + "，金额 " + amount.ToString("0.##"));
                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }
    }
}
