using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Reflection;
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
            IssueOutPrintData printData = new IssueOutPrintData
            {
                DepartmentName = "测试部门",
                Operator = "tester",
                CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };
            printData.Items.Add(new IssueOutPrintRow { Code = "T001", ProductName = "测试商品", Unit = "个", Quantity = 1 });
            using (IssueOutPrintDocument printDoc = new IssueOutPrintDocument(printData))
            {
                using (Bitmap bitmap = new Bitmap(827, 1169))
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    PageSettings settings = new PageSettings();
                    settings.PaperSize = new PaperSize("A4", 827, 1169);
                    PrintPageEventArgs args = new PrintPageEventArgs(graphics,
                        new Rectangle(56, 46, 715, 1077), new Rectangle(0, 0, 827, 1169), settings);
                    typeof(IssueOutPrintDocument)
                        .GetMethod("OnPrintPage", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(printDoc, new object[] { args });
                }
                Console.WriteLine("IssueOutPrintDocument OK");
            }
            using (StockTakeForm f = new StockTakeForm())
            {
                DataGridView grid = typeof(StockTakeForm)
                    .GetField("dgvItems", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(f) as DataGridView;
                if (grid == null || grid.ReadOnly || grid.Columns.Count <= 5 || grid.Columns[5].ReadOnly)
                    throw new Exception("StockTakeForm actual quantity column is read-only.");
                ThemeManager.ApplyTo(f);
                if (grid.ReadOnly || grid.Columns[5].ReadOnly)
                    throw new Exception("Theme apply should not lock actual quantity column.");
                for (int i = 0; i < grid.Columns.Count; i++)
                {
                    if (i != 5 && grid.Columns[i].Visible && !grid.Columns[i].ReadOnly)
                        throw new Exception("Only actual quantity column should be editable, column " + i + " is editable.");
                }
                Console.WriteLine("StockTakeForm OK");
            }
            StockTakePrintData takePrintData = new StockTakePrintData
            {
                TakeNo = "PDTEST",
                Operator = "tester",
                Status = "进行中",
                CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };
            takePrintData.Items.Add(new StockTakePrintRow
            {
                Code = "T001", ProductName = "测试商品", Unit = "个",
                SystemQty = 10, ActualQty = 9, Difference = -1, Remark = "损耗"
            });
            using (StockTakePrintDocument takePrintDoc = new StockTakePrintDocument(takePrintData))
            {
                using (Bitmap bitmap = new Bitmap(827, 1169))
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    PageSettings settings = new PageSettings();
                    settings.PaperSize = new PaperSize("A4", 827, 1169);
                    PrintPageEventArgs args = new PrintPageEventArgs(graphics,
                        new Rectangle(56, 46, 715, 1077), new Rectangle(0, 0, 827, 1169), settings);
                    typeof(StockTakePrintDocument)
                        .GetMethod("OnPrintPage", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(takePrintDoc, new object[] { args });
                }
                Console.WriteLine("StockTakePrintDocument OK");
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
            using (SettingsForm f = new SettingsForm())
            {
                Console.WriteLine("SettingsForm OK");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL: " + ex.Message);
            Console.WriteLine(ex.StackTrace);
        }
    }
}
