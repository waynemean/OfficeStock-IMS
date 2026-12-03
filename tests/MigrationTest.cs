using System;
using InventoryManager.Common;
using InventoryManager.Data;

internal static class MigrationTest
{
    private static void Main()
    {
        try
        {
            AppSettings.Initialize();
            System.IO.File.Delete(AppSettings.DbPath);

            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            DbHelper.ExecuteNonQuery("CREATE TABLE IssueOuts (Id INTEGER PRIMARY KEY AUTOINCREMENT, OutNo TEXT NOT NULL UNIQUE, DepartmentId INTEGER NOT NULL, TotalQuantity REAL NOT NULL DEFAULT 0, Operator TEXT NOT NULL, Remark TEXT, CreatedAt TEXT NOT NULL)");
            DbHelper.ExecuteNonQuery("INSERT INTO IssueOuts(OutNo,DepartmentId,TotalQuantity,Operator,Remark,CreatedAt) VALUES('OLD001',1,5,'admin','历史单据','" + now + "')");
            DbHelper.ExecuteNonQuery("CREATE TABLE SchemaVersions (Version INTEGER PRIMARY KEY, AppliedAt TEXT NOT NULL, Description TEXT)");
            DbHelper.ExecuteNonQuery("INSERT INTO SchemaVersions VALUES(1,'" + now + "','v1')");

            DatabaseInitializer.Initialize();
            int v = DbMigrator.Migrate();
            if (v != 2) throw new Exception("Target version should be 2, got " + v);

            object col = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='IssueOuts'");
            if (Convert.ToInt32(col) != 1) throw new Exception("IssueOuts lost during migration.");
            if (DbHelper.Query("SELECT * FROM IssueOuts").Columns["Receiver"] == null)
                throw new Exception("Receiver column not added.");

            object count = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM IssueOuts WHERE OutNo='OLD001'");
            if (Convert.ToInt32(count) != 1) throw new Exception("Historical issue-out lost during migration.");
            object receiver = DbHelper.ExecuteScalar("SELECT Receiver FROM IssueOuts WHERE OutNo='OLD001'");
            if (receiver == null || receiver == DBNull.Value || receiver.ToString() != "")
                throw new Exception("Historical receiver should be empty, got: " + receiver);

            object backupCount = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM IssueOuts");
            Console.WriteLine("MIGRATION TEST OK: v1 -> v2, historical data preserved, rows=" + backupCount);
        }
        catch (Exception ex)
        {
            Console.WriteLine("MIGRATION TEST FAIL: " + ex.Message);
            Console.WriteLine(ex.StackTrace);
            Environment.Exit(2);
        }
        finally
        {
            try { System.IO.File.Delete(AppSettings.DbPath); } catch { }
        }
    }

}
