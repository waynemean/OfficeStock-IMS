using System;
using System.Data;

namespace InventoryManager.Common
{
    /// <summary>
    /// 金额辅助：统一使用 decimal 进行金额解析、合计与格式化，减少浮点误差。
    /// 数据库仍以 REAL 存储，读写时转换为 decimal 保证显示与统计一致。
    /// </summary>
    public static class MoneyHelper
    {
        public static decimal ToDecimal(object value)
        {
            if (value == null || value == DBNull.Value) return 0m;
            decimal result;
            if (decimal.TryParse(value.ToString(), out result)) return result;
            double d;
            return double.TryParse(value.ToString(), out d) ? (decimal)d : 0m;
        }

        public static decimal Parse(string text)
        {
            decimal result;
            if (decimal.TryParse(text, out result)) return result;
            double d;
            return double.TryParse(text, out d) ? (decimal)d : 0m;
        }

        /// <summary>格式化为两位小数，用于金额展示。</summary>
        public static string Format(object value)
        {
            return ToDecimal(value).ToString("0.00");
        }

        /// <summary>格式化为带千分位的两位小数。</summary>
        public static string FormatWithThousands(object value)
        {
            return ToDecimal(value).ToString("N2");
        }

        /// <summary>按列对 DataTable 的金额列求和。</summary>
        public static decimal Sum(DataTable table, string columnName)
        {
            if (table == null || !table.Columns.Contains(columnName)) return 0m;
            decimal sum = 0m;
            foreach (DataRow row in table.Rows) sum += ToDecimal(row[columnName]);
            return sum;
        }

        /// <summary>销售金额 = 单价 × 数量，使用 decimal 计算。</summary>
        public static decimal Multiply(object price, object quantity)
        {
            return ToDecimal(price) * ToDecimal(quantity);
        }

        /// <summary>保留两位小数（四舍五入）。</summary>
        public static decimal Round(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
