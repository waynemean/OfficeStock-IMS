using System;
using System.Reflection;

namespace InventoryManager.Common
{
    /// <summary>
    /// 程序版本与数据库目标版本。数据库目标版本随程序版本递增，供 DbMigrator 使用。
    /// </summary>
    public static class AppVersion
    {
        private static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0, 0);

        public static string Display
        {
            get { return string.Format("v{0}.{1}.{2}", Current.Major, Current.Minor, Current.Build); }
        }

        public static int DatabaseTargetVersion
        {
            get { return 3; }
        }
    }
}
