using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;
using InventoryManager.Services;

internal static class LogicTest
{
    private static void Main()
    {
        try
        {
            Run();
            Console.WriteLine("LOGIC TEST OK: auth, stock, purchase-in, department issue-out, stock-take, reports, payables, backup, schema.");
        }
        catch (Exception ex)
        {
            string text = ex.Message + "\n" + ex.StackTrace;
            Console.WriteLine("LOGIC TEST FAIL: " + ex.Message);
            File.WriteAllText("logic-test-error.txt", text);
            Environment.Exit(2);
        }
    }

    private static void Run()
    {
        AppSettings.Initialize();
        ThemeManager.Initialize();
        DatabaseInitializer.Initialize();
        DbMigrator.Migrate();
        SupplierRepository.EnsureSeed();
        DepartmentRepository.EnsureSeed();

        DbHelper.ExecuteNonQuery("DELETE FROM StockTransactions");
        DbHelper.ExecuteNonQuery("DELETE FROM InventoryBalances");
        DbHelper.ExecuteNonQuery("DELETE FROM IssueOutItems");
        DbHelper.ExecuteNonQuery("DELETE FROM IssueOuts");
        DbHelper.ExecuteNonQuery("DELETE FROM StockTakeItems");
        DbHelper.ExecuteNonQuery("DELETE FROM StockTakes");
        DbHelper.ExecuteNonQuery("DELETE FROM Products WHERE Code LIKE '__%TEST%'");

        if (UserRepository.Authenticate("admin", "admin123") == null)
            throw new Exception("Default admin login failed.");

        int supplierId = SupplierRepository.GetAll()[0].Id;
        int departmentId = DepartmentRepository.GetAll(true)[0].Id;

        ProductRepository.Insert("__TEST__", "测试商品", "", "个", "测试", 5, 0, 2, null);
        int id = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT Id FROM Products WHERE Code='__TEST__'"));

        double balance = StockService.StockIn(id, 10, "logic test");
        if (Math.Abs(balance - 10) > 0.0001) throw new Exception("StockIn balance error: " + balance);

        balance = StockService.StockOut(id, 3, "logic test");
        if (Math.Abs(balance - 7) > 0.0001) throw new Exception("StockOut balance error: " + balance);

        bool blocked = false;
        try { StockService.StockOut(id, 100, "logic test"); }
        catch (InvalidOperationException) { blocked = true; }
        if (!blocked) throw new Exception("Insufficient stock was not blocked.");
        if (Math.Abs(StockRepository.GetBalance(id) - 7) > 0.0001)
            throw new Exception("Balance changed after blocked StockOut.");

        StockService.PurchaseIn(id, 20, 5, supplierId, "logic test purchase");
        if (Math.Abs(StockRepository.GetBalance(id) - 27) > 0.0001)
            throw new Exception("PurchaseIn balance error.");

        int personId = PersonRepository.Insert(new Person
        {
            Code = "__TEST_PERSON__", Name = "测试领用人", DepartmentId = departmentId, Enabled = true
        });
        if (PersonRepository.GetName(personId) != "测试领用人") throw new Exception("Person insert/read failed.");

        var items = new List<IssueOutItem>();
        items.Add(new IssueOutItem { ProductId = id, Quantity = 5 });
        AuthService.Login("admin", "admin123");
        int outId = IssueOutService.Create(departmentId, items, personId, "测试领用人", "logic test issue out");
        if (Math.Abs(StockRepository.GetBalance(id) - 22) > 0.0001)
            throw new Exception("IssueOut should deduct stock once.");
        IssueOut doc = IssueOutService.Get(outId);
        if (doc == null || doc.Items.Count != 1) throw new Exception("IssueOut detail missing.");
        if (doc.Receiver != "测试领用人") throw new Exception("IssueOut receiver not saved: " + doc.Receiver);
        if (!doc.ReceiverId.HasValue || doc.ReceiverId.Value != personId)
            throw new Exception("IssueOut receiver id not linked.");
        DataTable issueSearch = IssueOutService.Search("", "", "");
        if (!issueSearch.Columns.Contains("领用人")) throw new Exception("IssueOut search missing receiver column.");
        if (Convert.ToString(issueSearch.Rows[0]["领用人"]) != "测试领用人")
            throw new Exception("IssueOut search receiver mismatch.");

        DataTable deptConsume = IssueOutService.GetDepartmentConsumption("", "");
        if (deptConsume.Rows.Count == 0) throw new Exception("Department consumption report empty.");
        if (!deptConsume.Columns.Contains("领用人")) throw new Exception("Department consumption missing receiver column.");

        int takeId = StockTakeService.Create("logic test stock take");
        List<StockTakeItem> takeItems = StockTakeService.GetItems(takeId);
        if (takeItems.Count == 0) throw new Exception("Stock take snapshot empty.");
        double beforeTake = StockRepository.GetBalance(id);
        foreach (StockTakeItem item in takeItems)
        {
            if (item.ProductId == id) item.ActualQty = item.SystemQty + 2;
        }
        StockTakeService.SaveItems(takeId, takeItems);
        StockTakeService.Finish(takeId);
        if (Math.Abs(StockRepository.GetBalance(id) - (beforeTake + 2)) > 0.0001)
            throw new Exception("Stock take finish should adjust stock by difference.");

        DataTable summary = ReportRepository.GetSummary("", "");
        if (summary.Rows.Count == 0) throw new Exception("Report summary is empty.");
        DataTable payables = FinanceService.GetPayables();
        if (payables.Rows.Count == 0) throw new Exception("Payables empty.");
        double payableSum = 0;
        foreach (DataRow row in payables.Rows) payableSum += Convert.ToDouble(row["应付余额"]);
        FinanceService.RecordPayable(10, supplierId, null, "logic test payment");
        DataTable payables2 = FinanceService.GetPayables();
        double payableSum2 = 0;
        foreach (DataRow row in payables2.Rows) payableSum2 += Convert.ToDouble(row["应付余额"]);
        if (Math.Abs(payableSum2 - (payableSum - 10)) > 0.0001)
            throw new Exception("Recording payment should reduce payables.");

        DataTable logs = OperationLogRepository.Search("", "", "", 100);
        if (logs.Rows.Count < 2) throw new Exception("Operation logs missing.");

        AuthService.ChangePasswordAfterLogin("newpass123");
        if (UserRepository.Authenticate("admin", "newpass123") == null)
            throw new Exception("New password after first change is invalid.");

        if (ProductRepository.Search("").Columns["商品编码"] == null ||
            StockRepository.GetBalances("").Columns["当前库存"] == null ||
            StockRepository.GetTransactions("", "", "", "", 10).Columns["商品编码"] == null ||
            DepartmentRepository.Search("").Columns["部门名称"] == null ||
            PersonRepository.Search("").Columns["姓名"] == null ||
            IssueOutService.Search("", "", "").Columns["领用单号"] == null ||
            StockTakeService.Search("", "", "").Columns["盘点单号"] == null ||
            UserRepository.GetAll().Columns["账号"] == null ||
            OperationLogRepository.Search("", "", "", 10).Columns["用户"] == null)
            throw new Exception("Grid columns are not localized.");

        string rootDir = Path.GetFullPath(Path.Combine(AppSettings.AppDir, "..", ".."));
        string sample = Path.Combine(rootDir, "测试数据", "商品档案-测试数据.xlsx");
        if (File.Exists(sample))
        {
            DataTable imported = ExcelImportExportService.ImportProducts(sample);
            string exportPath = Path.Combine(AppSettings.AppDir, "excel-test.xlsx");
            ExcelImportExportService.Export(imported, exportPath, "测试");
            File.Delete(exportPath);
        }

        string templatePath = Path.Combine(AppSettings.AppDir, "template-test.xlsx");
        ExcelImportExportService.DownloadTemplate(templatePath, "人员档案",
            new[] { "工号", "姓名", "所属部门", "电话", "备注" },
            new[] { "P001", "张三", "行政部", "13800000000", "示例" });
        DataTable templateRows = ExcelImportExportService.Import(templatePath, "工号", "姓名", "所属部门", "电话", "备注");
        if (templateRows.Rows.Count != 1 || Convert.ToString(templateRows.Rows[0]["姓名"]) != "张三")
            throw new Exception("Excel template generate/import roundtrip failed.");
        File.Delete(templatePath);

        TestBackup();
        TestSchema();
    }

    private static void TestBackup()
    {
        string file = BackupService.CreateBackup();
        if (!File.Exists(file)) throw new Exception("Backup file not created: " + file);
    }

    private static void TestSchema()
    {
        object version = DbHelper.ExecuteScalar("SELECT MAX(Version) FROM SchemaVersions");
        if (Convert.ToInt32(version) != AppVersion.DatabaseTargetVersion)
            throw new Exception("Database version mismatch: " + version);
        string[] tables = { "Products", "StockTransactions", "Suppliers", "Departments", "People", "IssueOuts", "IssueOutItems",
            "StockTakes", "StockTakeItems", "Accounts", "PaymentRecords", "MenuShortcuts", "SchemaVersions" };
        foreach (string table in tables)
        {
            object count = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@t", DbHelper.P("@t", table));
            if (Convert.ToInt32(count) == 0) throw new Exception("Missing table: " + table);
        }
        if (DbHelper.Query("SELECT * FROM Products").Columns["Cost"] == null)
            throw new Exception("Products.Cost missing.");
        if (DbHelper.Query("SELECT * FROM StockTransactions").Columns["DepartmentId"] == null)
            throw new Exception("StockTransactions.DepartmentId missing.");
        if (DbHelper.Query("SELECT * FROM StockTransactions").Columns["ReferenceNo"] == null)
            throw new Exception("StockTransactions.ReferenceNo missing.");
        if (DbHelper.Query("SELECT * FROM IssueOuts").Columns["Receiver"] == null)
            throw new Exception("IssueOuts.Receiver migration missing.");
    }
}
