using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;

namespace InventoryManager.UI
{
    /// <summary>打印在盘点表上的一行商品。</summary>
    public class StockTakePrintRow
    {
        public string Code { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public double SystemQty { get; set; }
        public double ActualQty { get; set; }
        public double Difference { get; set; }
        public string Remark { get; set; }
    }

    /// <summary>库存盘点表打印数据。</summary>
    public class StockTakePrintData
    {
        public string TakeNo { get; set; }
        public string Operator { get; set; }
        public string Status { get; set; }
        public string CreatedAt { get; set; }
        public string FinishedAt { get; set; }
        public string Remark { get; set; }
        public List<StockTakePrintRow> Items { get; set; }

        public StockTakePrintData()
        {
            Items = new List<StockTakePrintRow>();
        }

        public double SystemTotal { get { return Sum(true); } }
        public double ActualTotal { get { return Sum(false); } }

        private double Sum(bool system)
        {
            double total = 0;
            foreach (StockTakePrintRow row in Items) total += system ? row.SystemQty : row.ActualQty;
            return total;
        }
    }

    /// <summary>A4 纵向输出库存盘点表，末页盘点人与复核人签字栏。</summary>
    public class StockTakePrintDocument : PrintDocument
    {
        private const int SideMargin = 56;
        private const int TopMargin = 46;
        private const int BottomMargin = 46;
        private const int RowHeight = 26;
        private const int HeaderHeight = 26;
        private const int FooterHeight = 150;

        private readonly StockTakePrintData _data;
        private int _rowIndex;

        public StockTakePrintDocument(StockTakePrintData data)
        {
            _data = data ?? new StockTakePrintData();
            DocumentName = "库存盘点表";
            UseA4Portrait();
        }

        private void UseA4Portrait()
        {
            DefaultPageSettings.Landscape = false;
            try
            {
                foreach (PaperSize size in PrinterSettings.PaperSizes)
                {
                    if (size.Kind == PaperKind.A4)
                    {
                        DefaultPageSettings.PaperSize = size;
                        return;
                    }
                }
            }
            catch { }

            try { DefaultPageSettings.PaperSize = new PaperSize("A4", 827, 1169); }
            catch { }
        }

        protected override void OnBeginPrint(PrintEventArgs e)
        {
            base.OnBeginPrint(e);
            _rowIndex = 0;
        }

        protected override void OnPrintPage(PrintPageEventArgs e)
        {
            base.OnPrintPage(e);

            Graphics g = e.Graphics;
            int left = SideMargin;
            int width = e.PageBounds.Width - SideMargin * 2;
            int right = left + width;
            int y = TopMargin;

            using (Font titleFont = new Font("宋体", 16, FontStyle.Bold))
            using (Font headerFont = new Font("宋体", 10, FontStyle.Bold))
            using (Font bodyFont = new Font("宋体", 10))
            using (Font noteFont = new Font("宋体", 9))
            using (SolidBrush ink = new SolidBrush(Color.Black))
            using (SolidBrush faint = new SolidBrush(Color.FromArgb(90, 90, 90)))
            using (Pen grid = new Pen(Color.FromArgb(90, 90, 90)))
            {
                Draw(g, "库存盘点表", titleFont, ink, left, y, width, 38, StringAlignment.Center);
                y += 40;
                Draw(g, "盘点单号：" + Value(_data.TakeNo) + "        状态：" + Value(_data.Status),
                    bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "操作人：" + Value(_data.Operator) + "        开始时间：" + Value(_data.CreatedAt),
                    bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "完成时间：" + Value(_data.FinishedAt), bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "备注：" + Value(_data.Remark), bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 30;

                int[] colWidths = ColumnWidths(width);
                string[] headers = { "序号", "商品编码", "商品名称", "单位", "账面数量", "实盘数量", "差异", "备注" };
                g.DrawRectangle(grid, left, y, width, HeaderHeight);
                int x = left;
                for (int c = 0; c < headers.Length; c++)
                {
                    Draw(g, headers[c], headerFont, ink, x + 2, y, colWidths[c] - 4, HeaderHeight,
                        c >= 4 && c <= 6 ? StringAlignment.Far : StringAlignment.Center);
                    x += colWidths[c];
                    if (c < headers.Length - 1) g.DrawLine(grid, x, y, x, y + HeaderHeight);
                }
                y += HeaderHeight;

                int rowsPerPage = Math.Max(1,
                    (e.PageBounds.Height - BottomMargin - FooterHeight - y) / RowHeight);
                int count = Math.Min(_data.Items.Count - _rowIndex, rowsPerPage);

                for (int r = 0; r < count; r++)
                {
                    StockTakePrintRow item = _data.Items[_rowIndex + r];
                    string[] cells = {
                        (_rowIndex + r + 1).ToString(), item.Code, item.ProductName, item.Unit,
                        item.SystemQty.ToString("0.##"), item.ActualQty.ToString("0.##"),
                        item.Difference.ToString("0.##"), item.Remark
                    };
                    g.DrawLine(grid, left, y, right, y);
                    x = left;
                    for (int c = 0; c < cells.Length; c++)
                    {
                        Draw(g, Value(cells[c]), bodyFont, ink, x + 2, y, colWidths[c] - 4, RowHeight,
                            c == 0 || c == 3 || (c >= 4 && c <= 6) ? StringAlignment.Center : StringAlignment.Near);
                        x += colWidths[c];
                        if (c < cells.Length - 1) g.DrawLine(grid, x, y, x, y + RowHeight);
                    }
                    y += RowHeight;
                }
                g.DrawLine(grid, left, y, right, y);
                _rowIndex += count;

                if (_rowIndex < _data.Items.Count)
                {
                    e.HasMorePages = true;
                    return;
                }

                Draw(g, "合计：" + _data.Items.Count + " 项，账面 " + _data.SystemTotal.ToString("0.##") +
                    "，实盘 " + _data.ActualTotal.ToString("0.##") + "，差异 " +
                    (_data.SystemTotal - _data.ActualTotal).ToString("0.##"),
                    headerFont, ink, left, y + 4, width, 26, StringAlignment.Far);
                y += 34;
                g.DrawLine(grid, left, y + 6, right, y + 6);
                Draw(g, "盘点人签字：________________________", bodyFont, ink,
                    left, y + 12, width / 2, 30, StringAlignment.Near);
                Draw(g, "复核人签字：________________________", bodyFont, ink,
                    left + width / 2, y + 12, width / 2, 30, StringAlignment.Near);
                Draw(g, "签字日期：______年______月______日    本表用于盘点归档与差异追溯。", noteFont, faint,
                    left, y + 52, width, 24, StringAlignment.Near);
            }
        }

        private static int[] ColumnWidths(int width)
        {
            int last = width - 45 - 90 - 170 - 45 - 80 - 80 - 70;
            if (last < 60) last = 60;
            return new[] { 45, 90, 170, 45, 80, 80, 70, last };
        }

        private static void Draw(Graphics g, string text, Font font, Brush brush,
            float x, float y, float width, float height, StringAlignment alignment)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text ?? "", font, brush, new RectangleF(x, y, width, height), format);
            }
        }

        private static string Value(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text;
        }
    }
}
