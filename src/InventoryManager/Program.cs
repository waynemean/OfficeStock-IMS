using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.UI;

namespace InventoryManager
{
    internal static class Program
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(
            [MarshalAs(UnmanagedType.LPWStr)] string appId);

        [STAThread]
        private static void Main()
        {
            try
            {
                CultureInfo culture = new CultureInfo("zh-CN");
                culture.DateTimeFormat.Calendar = new GregorianCalendar();
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                CultureInfo.DefaultThreadCurrentCulture = culture;
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                try { SetCurrentProcessExplicitAppUserModelID("OfficeStock.IMS.InventoryManager"); } catch { }

                AppSettings.Initialize();
                ThemeManager.Initialize();
                AppLogger.Info("Application started. " + AppVersion.Display);
                DatabaseInitializer.Initialize();
                DbMigrator.Migrate();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                while (true)
                {
                    using (LoginForm login = new LoginForm())
                    {
                        if (login.ShowDialog() != DialogResult.OK) break;
                    }
                    using (MainForm main = new MainForm())
                    {
                        main.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex);
                MessageBox.Show("程序启动失败：" + ex.Message, "办公用品库存管理系统", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
