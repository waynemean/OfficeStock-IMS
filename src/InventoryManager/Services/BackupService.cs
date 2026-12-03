using System;
using System.Collections.Generic;
using System.IO;
using InventoryManager.Common;
using InventoryManager.Data;

namespace InventoryManager.Services
{
    /// <summary>数据库备份与恢复：一键备份、备份列表、恢复前自动保护当前数据库。</summary>
    public static class BackupService
    {
        public static string CreateBackup()
        {
            if (!File.Exists(AppSettings.DbPath)) throw new InvalidOperationException("数据库文件不存在，无需备份。");
            if (!Directory.Exists(AppSettings.BackupDir)) Directory.CreateDirectory(AppSettings.BackupDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string target = Path.Combine(AppSettings.BackupDir, "inventory_backup_" + stamp + ".db");
            File.Copy(AppSettings.DbPath, target, true);
            OperationLogRepository.Add(AuthService.CurrentUserName, "数据备份", Path.GetFileName(target));
            return target;
        }

        public static List<string> ListBackups()
        {
            List<string> result = new List<string>();
            if (!Directory.Exists(AppSettings.BackupDir)) return result;
            string[] files = Directory.GetFiles(AppSettings.BackupDir, "*.db");
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);
            foreach (string file in files) result.Add(file);
            return result;
        }

        /// <summary>恢复备份：恢复前先自动备份当前数据库，防止误操作丢失数据。</summary>
        public static void Restore(string backupFile)
        {
            if (string.IsNullOrEmpty(backupFile) || !File.Exists(backupFile))
                throw new InvalidOperationException("备份文件不存在。");
            if (!File.Exists(AppSettings.DbPath))
                throw new InvalidOperationException("当前数据库不存在，无法恢复。");

            string safety = CreateBackup();
            try
            {
                File.Copy(backupFile, AppSettings.DbPath, true);
                OperationLogRepository.Add(AuthService.CurrentUserName, "数据恢复",
                    Path.GetFileName(backupFile) + "（恢复前备份：" + Path.GetFileName(safety) + "）");
            }
            catch { throw; }
        }
    }
}
