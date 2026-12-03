using System;
using System.Data;
using System.Data.SQLite;
using InventoryManager.Common;

namespace InventoryManager.Data
{
    public static class DbHelper
    {
        public static SQLiteConnection CreateConnection()
        {
            string connectionString = "Data Source=" + AppSettings.DbPath + ";Version=3;Pooling=True;";
            SQLiteConnection conn = new SQLiteConnection(connectionString);
            conn.Open();
            return conn;
        }

        public static SQLiteParameter P(string name, object value)
        {
            return new SQLiteParameter(name, value == null ? DBNull.Value : value);
        }

        public static int ExecuteNonQuery(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection conn = CreateConnection())
            {
                return ExecuteNonQuery(conn, null, sql, parameters);
            }
        }

        public static int ExecuteNonQuery(SQLiteConnection conn, SQLiteTransaction tran, string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteCommand cmd = CreateCommand(conn, tran, sql, parameters))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection conn = CreateConnection())
            {
                return ExecuteScalar(conn, null, sql, parameters);
            }
        }

        public static object ExecuteScalar(SQLiteConnection conn, SQLiteTransaction tran, string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteCommand cmd = CreateCommand(conn, tran, sql, parameters))
            {
                return cmd.ExecuteScalar();
            }
        }

        public static DataTable Query(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection conn = CreateConnection())
            using (SQLiteCommand cmd = CreateCommand(conn, null, sql, parameters))
            {
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public static DataTable Query(SQLiteConnection conn, SQLiteTransaction tran, string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteCommand cmd = CreateCommand(conn, tran, sql, parameters))
            {
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static SQLiteCommand CreateCommand(SQLiteConnection conn, SQLiteTransaction tran, string sql, SQLiteParameter[] parameters)
        {
            SQLiteCommand cmd = new SQLiteCommand(sql, conn);
            if (tran != null)
            {
                cmd.Transaction = tran;
            }
            if (parameters != null)
            {
                cmd.Parameters.AddRange(parameters);
            }
            return cmd;
        }
    }
}
