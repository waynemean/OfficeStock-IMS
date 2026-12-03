using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;

namespace InventoryManager.UI
{
    /// <summary>打印在领用明细单上的一行商品。</summary>
    public class IssueOutPrintRow
    {
        public string Code { get; set; }
        public string ProductName { get; set; }
        public string Spec { get; set; }
        public string Unit { get; set; }
        public double Quantity { get; set; }
    }

    /// <summary>领用明细单打印数据。</summary>
    public class IssueOutPrintData
    {
        public string OutNo { get; set; }
        public string DepartmentName { get; set; }
        public string Receiver { get; set; }
        public string Operator { get; set; }
        public string CreatedAt { get; set; }
        public string Remark { get; set; }
        public List<IssueOutPrintRow> Items { get; set; }

        public IssueOutPrintData()
        {
            Items = new List<IssueOutPrintRow>();
        }

        public double TotalQuantity
        {
            get
            {
                double total = 0;
                foreach (IssueOutPrintRow row in Items) total += row.Quantity;
                return total;
            }
        }
    }

    /// <summary>A4 纵向输出部门领用明细单，末页带领用人签字栏，便于归档回溯。</summary>
    public class IssueOutPrintDocument : PrintDocument
    {
        private const int SideMargin = 56;
        private const int TopMargin = 46;
        private const int BottomMargin = 46;
        private const int RowHeight = 26;
        private const int HeaderHeight = 26;
        private const int FooterHeight = 150;

        private readonly IssueOutPrintData _data;
        private int _rowIndex;

        public IssueOutPrintDocument(IssueOutPrintData data)
        {
            _data = data ?? new IssueOutPrintData();
            DocumentName = "部门领用明细单";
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
                Draw(g, "部门领用明细单", titleFont, ink, left, y, width, 38, StringAlignment.Center);
                y += 40;
                Draw(g, "领用单号：" + (string.IsNullOrEmpty(_data.OutNo) ? "________________（保存后生成）" : _data.OutNo),
                    bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "领用部门：" + Value(_data.DepartmentName) + "        操作人：" + Value(_data.Operator),
                    bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "领用人：" + (string.IsNullOrEmpty(_data.Receiver) ? "（未填写，请签字确认）" : _data.Receiver) +
                    "        制单时间：" + Value(_data.CreatedAt), bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 24;
                Draw(g, "备注：" + Value(_data.Remark), bodyFont, ink, left, y, width, 22, StringAlignment.Near);
                y += 30;

                int[] colWidths = ColumnWidths(width);
                string[] headers = { "序号", "商品编码", "商品名称", "规格", "单位", "数量" };
                g.DrawRectangle(grid, left, y, width, HeaderHeight);
                int x = left;
                for (int c = 0; c < headers.Length; c++)
                {
                    Draw(g, headers[c], headerFont, ink, x + 2, y, colWidths[c] - 4, HeaderHeight,
                        c == 5 ? StringAlignment.Far : StringAlignment.Center);
                    x += colWidths[c];
                    if (c < headers.Length - 1) g.DrawLine(grid, x, y, x, y + HeaderHeight);
                }
                y += HeaderHeight;

                int rowsPerPage = Math.Max(1,
                    (e.PageBounds.Height - BottomMargin - FooterHeight - y) / RowHeight);
                int count = Math.Min(_data.Items.Count - _rowIndex, rowsPerPage);

                for (int r = 0; r < count; r++)
                {
                    IssueOutPrintRow item = _data.Items[_rowIndex + r];
                    string[] cells = {
                        (_rowIndex + r + 1).ToString(),
                        item.Code, item.ProductName, item.Spec, item.Unit,
                        item.Quantity.ToString("0.##")
                    };
                    g.DrawLine(grid, left, y, right, y);
                    x = left;
                    for (int c = 0; c < cells.Length; c++)
                    {
                        Draw(g, Value(cells[c]), bodyFont, ink, x + 2, y, colWidths[c] - 4, RowHeight,
                            c == 0 || c == 4 || c == 5 ? StringAlignment.Center : StringAlignment.Near);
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

                Draw(g, "合计：" + _data.Items.Count + " 项，共 " + _data.TotalQuantity.ToString("0.##") + " 件",
                    headerFont, ink, left, y + 4, width, 26, StringAlignment.Far);
                y += 34;
                g.DrawLine(grid, left, y + 6, right, y + 6);
                Draw(g, "领用人签字：________________________________________", bodyFont, ink,
                    left, y + 12, width / 2, 30, StringAlignment.Near);
                Draw(g, "签字日期：______年______月______日", bodyFont, ink,
                    left + width / 2, y + 12, width / 2, 30, StringAlignment.Near);
                Draw(g, "注：本单为领用明细归档凭证，请领用人签字确认后归档留存。", noteFont, faint,
                    left, y + 52, width, 24, StringAlignment.Near);
            }
        }

        private static int[] ColumnWidths(int width)
        {
            int last = width - 48 - 110 - 210 - 110 - 56;
            if (last < 70) last = 70;
            return new[] { 48, 110, 210, 110, 56, last };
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
