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

        public static DataTable ImportProducts(string filePath)
        {
            DataTable table = new DataTable();
            string[] columns = { "编码", "名称", "规格", "单位", "分类" };
            foreach (string column in columns)
            {
                table.Columns.Add(column, typeof(string));
            }

            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                IWorkbook workbook;
                string ext = Path.GetExtension(filePath).ToLower();
                if (ext == ".xls")
                {
                    workbook = new HSSFWorkbook(fs);
                }
                else
                {
                    workbook = new XSSFWorkbook(fs);
                }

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
                        string value = cell == null ? "" : Convert.ToString(cell).Trim();
                        newRow[c] = value;
                        if (value.Length > 0) any = true;
                    }
                    if (any) table.Rows.Add(newRow);
                }
            }
            return table;
        }
    }
}
