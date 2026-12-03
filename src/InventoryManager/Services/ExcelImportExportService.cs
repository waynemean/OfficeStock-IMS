using System;
using System.Data;
using System.IO;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace InventoryManager.Services
{
    public static class ExcelImportExportService
    {
        public static void Export(DataTable table, string filePath, string sheetName)
        {
            IWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet(string.IsNullOrEmpty(sheetName) ? "Sheet1" : sheetName);

            IRow header = sheet.CreateRow(0);
            ICellStyle headerStyle = workbook.CreateCellStyle();
            IFont font = workbook.CreateFont();
            font.IsBold = true;
            headerStyle.SetFont(font);
            for (int i = 0; i < table.Columns.Count; i++)
            {
                ICell cell = header.CreateCell(i);
                cell.SetCellValue(table.Columns[i].ColumnName);
                cell.CellStyle = headerStyle;
            }

            for (int r = 0; r < table.Rows.Count; r++)
            {
                IRow row = sheet.CreateRow(r + 1);
                for (int c = 0; c < table.Columns.Count; c++)
                {
                    object value = table.Rows[r][c];
                    ICell cell = row.CreateCell(c);
                    if (value == null || value == DBNull.Value) continue;
                    if (value is double || value is float || value is decimal || value is int || value is long)
                    {
                        cell.SetCellValue(Convert.ToDouble(value));
                    }
                    else
                    {
                        cell.SetCellValue(Convert.ToString(value));
                    }
                }
            }

            for (int i = 0; i < table.Columns.Count; i++)
            {
                sheet.SetColumnWidth(i, 16 * 256);
            }

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                workbook.Write(fs);
            }
        }

        /// <summary>通用导入：按指定列顺序读取 Excel 第一个工作表，首行为表头（跳过）。</summary>
        public static DataTable Import(string filePath, params string[] columns)
        {
            DataTable table = new DataTable();
            foreach (string column in columns) table.Columns.Add(column, typeof(string));

            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                IWorkbook workbook;
                string ext = Path.GetExtension(filePath).ToLower();
                workbook = ext == ".xls" ? (IWorkbook)new HSSFWorkbook(fs) : new XSSFWorkbook(fs);
                ISheet sheet = workbook.GetSheetAt(0);
                int firstRow = sheet.FirstRowNum + 1;
                for (int r = firstRow; r <= sheet.LastRowNum; r++)
                {
                    IRow row = sheet.GetRow(r);
                    if (row == null) continue;
                    DataRow newRow = table.NewRow();
                    bool any = false;
                    for (int c = 0; c < columns.Length; c++)
                    {
                        ICell cell = row.GetCell(c);
                        string value = CellText(cell);
                        newRow[c] = value;
                        if (value.Length > 0) any = true;
                    }
                    if (any) table.Rows.Add(newRow);
                }
            }
            return table;
        }

        public static DataTable ImportProducts(string filePath)
        {
            return Import(filePath, "编码", "名称", "规格", "单位", "分类");
        }

        /// <summary>生成导入模板：首行表头加粗，可附一行示例数据。</summary>
        public static void DownloadTemplate(string filePath, string sheetName, string[] columns, string[] sample)
        {
            IWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet(string.IsNullOrEmpty(sheetName) ? "模板" : sheetName);
            IRow header = sheet.CreateRow(0);
            ICellStyle style = workbook.CreateCellStyle();
            IFont font = workbook.CreateFont();
            font.IsBold = true;
            style.SetFont(font);
            for (int i = 0; i < columns.Length; i++)
            {
                ICell cell = header.CreateCell(i);
                cell.SetCellValue(columns[i]);
                cell.CellStyle = style;
                sheet.SetColumnWidth(i, 18 * 256);
            }
            if (sample != null && sample.Length > 0)
            {
                IRow row = sheet.CreateRow(1);
                for (int i = 0; i < columns.Length && i < sample.Length; i++)
                    row.CreateCell(i).SetCellValue(sample[i]);
            }
            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                workbook.Write(fs);
            }
        }

        private static string CellText(ICell cell)
        {
            if (cell == null) return "";
            switch (cell.CellType)
            {
                case CellType.Numeric:
                    return DateUtil.IsCellDateFormatted(cell)
                        ? cell.DateCellValue.ToString("yyyy-MM-dd")
                        : cell.NumericCellValue.ToString();
                case CellType.Boolean:
                    return cell.BooleanCellValue ? "是" : "否";
                default:
                    return Convert.ToString(cell).Trim();
            }
        }
    }
}
