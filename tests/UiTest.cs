using System;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Services;
using InventoryManager.UI;

internal static class UiTest
{
    [STAThread]
    private static void Main()
    {
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("zh-CN");
            AppSettings.Initialize();
            ThemeManager.Initialize();
            DatabaseInitializer.Initialize();
            DbMigrator.Migrate();
            SupplierRepository.EnsureSeed();
            DepartmentRepository.EnsureSeed();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AuthService.Login("admin", "admin123");
            Console.WriteLine("creating IssueOutForm...");
            using (IssueOutForm f = new IssueOutForm())
            {
                Console.WriteLine("IssueOutForm OK");
            }
            using (StockTakeForm f = new StockTakeForm())
            {
                Console.WriteLine("StockTakeForm OK");
            }
            using (PeopleManagementForm f = new PeopleManagementForm())
            {
                Console.WriteLine("PeopleManagementForm OK");
            }
            using (FinanceForm f = new FinanceForm())
            {
                Console.WriteLine("FinanceForm OK");
            }
            using (ReportForm f = new ReportForm())
            {
                Console.WriteLine("ReportForm OK");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL: " + ex.Message);
            Console.WriteLine(ex.StackTrace);
        }
    }
}
