using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace InventoryManager.Common
{
    /// <summary>零依赖趋势图绘制：渐变柱、坐标网格、图例与数值标注。</summary>
    public static class ChartRenderer
    {
        public static void DrawSalesTrend(Graphics g, Rectangle area, DataTable data, Font font)
        {
            if (g == null || data == null || data.Rows.Count == 0) return;
            int left = area.Left + 52, right = area.Right - 16;
            int top = area.Top + 36, bottom = area.Bottom - 30;
            if (right <= left || bottom <= top) return;

            string valueColumn = data.Columns.Contains("领用数量") ? "领用数量" :
                (data.Columns.Contains("销售额") ? "销售额" : "");
            if (valueColumn.Length == 0) return;
            double max = 1;
            foreach (DataRow row in data.Rows)
                max = Math.Max(max, Convert.ToDouble(row[valueColumn]));

            Color axis = ThemeManager.Current.Secondary;
            Color grid = ThemeManager.Current.GridLine;
            Color accent = ThemeManager.Current.Accent;

            using (Pen gridPen = new Pen(grid))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = (int)(top + (bottom - top) * i / 4.0);
                    g.DrawLine(gridPen, left, y, right, y);
                }
            }
            using (Pen axisPen = new Pen(axis, 1.5f))
            {
                g.DrawLine(axisPen, left, top, left, bottom);
                g.DrawLine(axisPen, left, bottom, right, bottom);
            }

            using (Font labelFont = new Font("微软雅黑", 8))
            using (Brush labelBrush = new SolidBrush(axis))
            {
                for (int i = 0; i <= 4; i++)
                {
                    double value = max * (4 - i) / 4.0;
                    int y = (int)(top + (bottom - top) * i / 4.0);
                    g.DrawString(value.ToString("0"), labelFont, labelBrush, area.Left + 4, y - 6);
                }
            }

            int n = data.Rows.Count;
            double step = (right - left - 12) / Math.Max(n, 1);
            int barWidth = (int)Math.Max(8, Math.Min(36, step - 10));
            for (int i = 0; i < n; i++)
            {
                double value = Convert.ToDouble(data.Rows[i][valueColumn]);
                int h = (int)((bottom - top) * value / max);
                int x = (int)(left + 6 + i * step);
                if (h > 0)
                {
                    Rectangle rect = new Rectangle(x, bottom - h, barWidth, h);
                    using (LinearGradientBrush brush = new LinearGradientBrush(rect, accent,
                        Color.FromArgb(120, accent.R, accent.G, accent.B), LinearGradientMode.Vertical))
                        g.FillRectangle(brush, rect);
                }
                string label = data.Rows[i]["日期"].ToString();
                if (label.Length >= 5) label = label.Substring(5);
                using (Font labelFont = new Font("微软雅黑", 8))
                using (Brush labelBrush = new SolidBrush(axis))
                    g.DrawString(label, labelFont, labelBrush, x - 2, bottom + 6);
            }

            using (Font legendFont = new Font("微软雅黑", 9, FontStyle.Bold))
            using (Brush legendBrush = new SolidBrush(ThemeManager.Current.TextMain))
                g.DrawString("■ " + (valueColumn == "领用数量" ? "领用数量" : "销售额"), legendFont, legendBrush, area.Left + 8, area.Top + 8);
        }
    }
}
