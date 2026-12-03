using System;
using System.Data.SQLite;
using InventoryManager.Common;

namespace InventoryManager.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize()
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            {
                using (SQLiteTransaction tran = conn.BeginTransaction())
                {
                    CreateSchema(conn, tran);
                    CreateDefaultAdmin(conn, tran);
                    SeedDefaults(conn, tran);
                    tran.Commit();
                }
            }
        }

        private static void CreateSchema(SQLiteConnection conn, SQLiteTransaction tran)
        {
            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS Products (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Code TEXT NOT NULL UNIQUE," +
                "Name TEXT NOT NULL," +
                "Spec TEXT," +
                "Unit TEXT," +
                "Category TEXT," +
                "Cost REAL NOT NULL DEFAULT 0," +
                "Price REAL NOT NULL DEFAULT 0," +
                "WarningStock REAL NOT NULL DEFAULT 0," +
                "ImagePath TEXT," +
                "Enabled INTEGER NOT NULL DEFAULT 1," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS InventoryBalances (" +
                "ProductId INTEGER PRIMARY KEY," +
                "Quantity REAL NOT NULL DEFAULT 0," +
                "UpdatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS StockTransactions (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "ProductId INTEGER NOT NULL," +
                "Type TEXT NOT NULL," +
                "Quantity REAL NOT NULL," +
                "BeforeQty REAL NOT NULL," +
                "AfterQty REAL NOT NULL," +
                "Operator TEXT NOT NULL," +
                "Remark TEXT," +
                "SupplierId INTEGER," +
                "DepartmentId INTEGER," +
                "ReferenceNo TEXT," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS Departments (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Code TEXT NOT NULL UNIQUE," +
                "Name TEXT NOT NULL," +
                "Contact TEXT," +
                "Phone TEXT," +
                "Remark TEXT," +
                "Enabled INTEGER NOT NULL DEFAULT 1," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS IssueOuts (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "OutNo TEXT NOT NULL UNIQUE," +
                "DepartmentId INTEGER NOT NULL," +
                "TotalQuantity REAL NOT NULL DEFAULT 0," +
                "Operator TEXT NOT NULL," +
                "Receiver TEXT NOT NULL DEFAULT ''," +
                "ReceiverId INTEGER," +
                "Remark TEXT," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS People (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Code TEXT NOT NULL UNIQUE," +
                "Name TEXT NOT NULL," +
                "DepartmentId INTEGER," +
                "Phone TEXT," +
                "Remark TEXT," +
                "Enabled INTEGER NOT NULL DEFAULT 1," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS IssueOutItems (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "OutId INTEGER NOT NULL," +
                "ProductId INTEGER NOT NULL," +
                "Quantity REAL NOT NULL," +
                "UnitCost REAL NOT NULL DEFAULT 0)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS StockTakes (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "TakeNo TEXT NOT NULL UNIQUE," +
                "Operator TEXT NOT NULL," +
                "Remark TEXT," +
                "Status TEXT NOT NULL DEFAULT '进行中'," +
                "CreatedAt TEXT NOT NULL," +
                "FinishedAt TEXT)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS StockTakeItems (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "TakeId INTEGER NOT NULL," +
                "ProductId INTEGER NOT NULL," +
                "SystemQty REAL NOT NULL DEFAULT 0," +
                "ActualQty REAL NOT NULL," +
                "Difference REAL NOT NULL DEFAULT 0," +
                "Remark TEXT)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS Suppliers (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Name TEXT NOT NULL," +
                "Contact TEXT," +
                "Phone TEXT," +
                "Address TEXT," +
                "Enabled INTEGER NOT NULL DEFAULT 1," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS Accounts (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Name TEXT NOT NULL UNIQUE," +
                "Remark TEXT," +
                "Enabled INTEGER NOT NULL DEFAULT 1)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS PaymentRecords (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Type TEXT NOT NULL," +
                "PartyId INTEGER NOT NULL," +
                "Amount REAL NOT NULL," +
                "AccountId INTEGER," +
                "ReferenceNo TEXT," +
                "Remark TEXT," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS Users (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "UserName TEXT NOT NULL UNIQUE," +
                "Role TEXT NOT NULL," +
                "PasswordHash TEXT NOT NULL," +
                "Salt TEXT NOT NULL," +
                "Enabled INTEGER NOT NULL DEFAULT 1," +
                "MustChangePassword INTEGER NOT NULL DEFAULT 1," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS OperationLogs (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "UserName TEXT NOT NULL," +
                "Action TEXT NOT NULL," +
                "Detail TEXT," +
                "CreatedAt TEXT NOT NULL)");

            Execute(conn, tran,
                "CREATE TABLE IF NOT EXISTS MenuShortcuts (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "Key TEXT NOT NULL UNIQUE," +
                "Title TEXT NOT NULL," +
                "SortOrder INTEGER NOT NULL DEFAULT 0," +
                "Enabled INTEGER NOT NULL DEFAULT 1)");

            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Products_Code ON Products(Code)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Products_Name ON Products(Name)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Products_Warning ON Products(WarningStock)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Transactions_Date ON StockTransactions(CreatedAt)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Transactions_Product ON StockTransactions(ProductId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Transactions_Supplier ON StockTransactions(SupplierId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Transactions_Department ON StockTransactions(DepartmentId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Departments_Code ON Departments(Code)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_IssueOuts_Date ON IssueOuts(CreatedAt)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_IssueOuts_Department ON IssueOuts(DepartmentId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_People_Code ON People(Code)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_People_Name ON People(Name)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_People_Department ON People(DepartmentId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_IssueOutItems_Out ON IssueOutItems(OutId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_IssueOutItems_Product ON IssueOutItems(ProductId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_StockTakes_Date ON StockTakes(CreatedAt)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_StockTakeItems_Take ON StockTakeItems(TakeId)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_PaymentRecords_Date ON PaymentRecords(CreatedAt)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_PaymentRecords_Party ON PaymentRecords(PartyId,Type)");
            Execute(conn, tran, "CREATE INDEX IF NOT EXISTS IX_Logs_Date ON OperationLogs(CreatedAt)");
        }

        private static void CreateDefaultAdmin(SQLiteConnection conn, SQLiteTransaction tran)
        {
            object count = DbHelper.ExecuteScalar(conn, tran, "SELECT COUNT(*) FROM Users WHERE UserName='admin'");
            if (count != null && Convert.ToInt32(count) == 0)
            {
                string salt = PasswordHelper.CreateSalt();
                string hash = PasswordHelper.Hash("admin123", salt);
                DbHelper.ExecuteNonQuery(conn, tran,
                    "INSERT INTO Users(UserName,Role,PasswordHash,Salt,Enabled,MustChangePassword,CreatedAt) " +
                    "VALUES('admin','管理员',@hash,@salt,1,1,@now)",
                    DbHelper.P("@hash", hash),
                    DbHelper.P("@salt", salt),
                    DbHelper.P("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            }
        }

        private static void SeedDefaults(SQLiteConnection conn, SQLiteTransaction tran)
        {
            Execute(conn, tran, "INSERT OR IGNORE INTO Accounts(Name,Remark,Enabled) VALUES('现金','默认付款账户',1)");
            Execute(conn, tran, "INSERT OR IGNORE INTO Accounts(Name,Remark,Enabled) VALUES('银行卡','默认付款账户',1)");

            string[] keys =
            {
                "purchase_in", "issue_out", "stock_query", "stock_warning", "stock_take",
                "payable", "supplier_reconcile", "dept_consume",
                "products", "departments", "people", "suppliers", "menu"
            };
            string[] titles =
            {
                "采购入库", "部门领用", "库存查询", "库存预警", "库存盘点",
                "应付账款", "供应商对账", "部门消耗",
                "商品档案", "部门档案", "人员档案", "供应商档案", "菜单自定义"
            };
            for (int i = 0; i < keys.Length; i++)
            {
                Execute(conn, tran,
                    "INSERT OR IGNORE INTO MenuShortcuts(Key,Title,SortOrder,Enabled) VALUES(@k,@t,@s,1)",
                    DbHelper.P("@k", keys[i]), DbHelper.P("@t", titles[i]), DbHelper.P("@s", i));
            }
        }

        private static void Execute(SQLiteConnection conn, SQLiteTransaction tran, string sql, params SQLiteParameter[] parameters)
        {
            DbHelper.ExecuteNonQuery(conn, tran, sql, parameters);
        }
    }
}
