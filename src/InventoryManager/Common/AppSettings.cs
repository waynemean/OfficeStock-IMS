using System;
using System.IO;

namespace InventoryManager.Common
{
    public static class AppSettings
    {
        public static string AppDir { get; private set; }
        public static string DbPath { get; private set; }
        public static string LogDir { get; private set; }
        public static string ExportDir { get; private set; }
        public static string BackupDir { get; private set; }
        public static string ConfigDir { get; private set; }
        public static string ThemeConfigPath { get; private set; }
        public static string MenuConfigPath { get; private set; }
        public static string SettingsConfigPath { get; private set; }
        public static string NoticePath { get; private set; }

        public static void Initialize()
        {
            AppDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!AppDir.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                AppDir += Path.DirectorySeparatorChar;
            }
            Environment.CurrentDirectory = AppDir;
            DbPath = Path.Combine(AppDir, "officestock.db");
            LogDir = Path.Combine(AppDir, "logs");
            ExportDir = Path.Combine(AppDir, "exports");
            BackupDir = Path.Combine(AppDir, "backups");
            ConfigDir = Path.Combine(AppDir, "config");
            ThemeConfigPath = Path.Combine(ConfigDir, "theme.json");
            MenuConfigPath = Path.Combine(ConfigDir, "menu.json");
            SettingsConfigPath = Path.Combine(ConfigDir, "settings.json");
            NoticePath = Path.Combine(ConfigDir, "notice.txt");
            EnsureDir(LogDir);
            EnsureDir(ExportDir);
            EnsureDir(BackupDir);
            EnsureDir(ConfigDir);
            StockWarningSettings.Initialize();
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
