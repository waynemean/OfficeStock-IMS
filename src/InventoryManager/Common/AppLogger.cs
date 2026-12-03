using System;
using System.IO;
using System.Text;

namespace InventoryManager.Common
{
    public static class AppLogger
    {
        private static readonly object Sync = new object();

        public static void Error(Exception ex)
        {
            Write("ERROR", ex == null ? "unknown error" : ex.ToString());
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        private static void Write(string level, string message)
        {
            try
            {
                string file = Path.Combine(AppSettings.LogDir, "error.log");
                StringBuilder sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.Append(" [").Append(level).Append("] ");
                sb.AppendLine(message);
                lock (Sync)
                {
                    File.AppendAllText(file, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
            }
        }
    }
}
