using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using InventoryManager.Common;

namespace InventoryManager.Data
{
    /// <summary>
    /// 数据库版本迁移器。启动时在 DatabaseInitializer 之后执行，只在旧结构上做增量变更，
    /// 不重建表、不覆盖用户密码和业务数据；升级前自动备份数据库。
    /// 本版本为全新项目，初始结构由 DatabaseInitializer 建好，迁移器仅保留框架供后续升级使用。
    /// </summary>
    public static class DbMigrator
    {
        public static int Migrate()
        {
            int current = GetCurrentVersion();
            int target = AppVersion.DatabaseTargetVersion;
            if (current >= target) return current;

            BackupDatabase(current, target);
            AppLogger.Info(string.Format("数据库迁移开始：{0} -> {1}", current, target));

            using (SQLiteConnection conn = DbHelper.CreateConnection())
            {
                for (int version = current + 1; version <= target; version++)
                {
                    using (SQLiteTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            Apply(conn, tran, version);
                            DbHelper.ExecuteNonQuery(conn, tran,
                                "INSERT INTO SchemaVersions(Version,AppliedAt,Description) VALUES(@v,@t,@d)",
                                DbHelper.P("@v", version),
                                DbHelper.P("@t", Now()),
                                DbHelper.P("@d", Description(version)));
                            tran.Commit();
                            AppLogger.Info("数据库迁移完成，版本 " + version);
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
            }
            return target;
        }

        private static void Apply(SQLiteConnection conn, SQLiteTransaction tran, int version)
        {
            switch (version)
            {
                case 1:
                    // 初始结构由 DatabaseInitializer 创建，这里留空供后续版本增量升级使用。
                    break;
                case 2:
                    // 领用单增加领用人字段，历史单据留空（显示"未记录"），不改动原有数据。
                    // 全新库的建表语句已含该列，先检查避免重复添加。
                    if (!ColumnExists(conn, tran, "IssueOuts", "Receiver"))
                    {
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "ALTER TABLE IssueOuts ADD COLUMN Receiver TEXT NOT NULL DEFAULT ''");
                    }
                    break;
                case 3:
                    // 新增人员档案表，领用单增加领用人关联ID。
                    DbHelper.ExecuteNonQuery(conn, tran,
                        "CREATE TABLE IF NOT EXISTS People (" +
                        "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                        "Code TEXT NOT NULL UNIQUE," +
                        "Name TEXT NOT NULL," +
                        "DepartmentId INTEGER," +
                        "Phone TEXT," +
                        "Remark TEXT," +
                        "Enabled INTEGER NOT NULL DEFAULT 1," +
                        "CreatedAt TEXT NOT NULL)");
                    if (!ColumnExists(conn, tran, "IssueOuts", "ReceiverId"))
                    {
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "ALTER TABLE IssueOuts ADD COLUMN ReceiverId INTEGER");
                    }
                    DbHelper.ExecuteNonQuery(conn, tran,
                        "CREATE INDEX IF NOT EXISTS IX_IssueOuts_Receiver ON IssueOuts(ReceiverId)");
                    break;
                default:
                    throw new InvalidOperationException("未知的数据库版本：" + version);
            }
        }

        private static bool ColumnExists(SQLiteConnection conn, SQLiteTransaction tran, string table, string column)
        {
            object value = DbHelper.ExecuteScalar(conn, tran,
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@t", DbHelper.P("@t", table));
            if (value == null || Convert.ToInt32(value) == 0) return false;
            DataTable columns = DbHelper.Query(conn, tran, "PRAGMA table_info(" + table + ")");
            foreach (DataRow row in columns.Rows)
            {
                if (string.Equals(row["name"].ToString(), column, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static int GetCurrentVersion()
        {
            using (SQLiteConnection conn = DbHelper.CreateConnection())
            {
                object table = DbHelper.ExecuteScalar(conn, null,
                    "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='SchemaVersions'");
                if (table == null || Convert.ToInt32(table) == 0)
                {
                    using (SQLiteTransaction tran = conn.BeginTransaction())
                    {
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "CREATE TABLE IF NOT EXISTS SchemaVersions (" +
                            "Version INTEGER PRIMARY KEY," +
                            "AppliedAt TEXT NOT NULL," +
                            "Description TEXT)");
                        DbHelper.ExecuteNonQuery(conn, tran,
                            "INSERT OR IGNORE INTO SchemaVersions(Version,AppliedAt,Description) VALUES(0,@t,@d)",
                            DbHelper.P("@t", Now()), DbHelper.P("@d", "初始版本"));
                        tran.Commit();
                    }
                    return 0;
                }
                object value = DbHelper.ExecuteScalar(conn, null, "SELECT MAX(Version) FROM SchemaVersions");
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }

        private static void BackupDatabase(int from, int to)
        {
            try
            {
                if (!File.Exists(AppSettings.DbPath)) return;
                string name = string.Format("officestock_v{0}_to_v{1}_{2}.db", from, to, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                string dest = Path.Combine(AppSettings.BackupDir, name);
                File.Copy(AppSettings.DbPath, dest, true);
                AppLogger.Info("迁移前数据库已备份：" + dest);
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex);
            }
        }

        private static string Description(int version)
        {
            switch (version)
            {
                case 1: return "办公用品库存管理初始结构";
                case 2: return "领用单增加领用人字段";
                case 3: return "新增人员档案表，领用单关联领用人";
                default: return "功能升级";
            }
        }

        private static string Now()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
}
