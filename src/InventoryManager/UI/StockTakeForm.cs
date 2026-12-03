using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>库存盘点：新建盘点单快照系统库存，录入实盘数，完成后按盈亏调整库存。</summary>
    public partial class StockTakeForm : Form
    {
        private TextBox txtRemark;
        private Label lblStatus;
        private DataGridView dgvItems;
        private DataGridView dgvHistory;
        private DataTable _itemTable;
        private int _currentTakeId;

        public StockTakeForm()
        {
            Text = "库存盘点";
            BackColor = UiHelper.Background;
            ClientSize = new Size(980, 660);
            BuildUi();
            LoadHistory();
            ThemeManager.ThemeChanged += delegate { ApplyItemEditability(); };
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = UiHelper.Surface, Tag = "card" };
            bar.Controls.Add(new Label { Text = "备注", Location = new Point(14, 18), Size = new Size(50, 26), ForeColor = UiHelper.TextMain });
            txtRemark = new TextBox { Location = new Point(68, 14), Size = new Size(220, 28) };
            bar.Controls.Add(txtRemark);
            bar.Controls.Add(B("新建盘点", 300, delegate { OnNew(); }, true));
            bar.Controls.Add(B("保存实盘数", 400, delegate { OnSave(); }, false));
            bar.Controls.Add(B("完成盘点", 500, delegate { OnFinish(); }, true));
            bar.Controls.Add(B("打印", 600, delegate { OnPrint(); }, false));
            bar.Controls.Add(B("导出差异", 700, delegate { OnExport(); }, false));
            lblStatus = new Label { Location = new Point(810, 18), Size = new Size(160, 26), ForeColor = UiHelper.Secondary, Font = new Font("微软雅黑", 9) };
            bar.Controls.Add(lblStatus);

            Label lblItems = new Label { Text = "盘点明细（直接修改「实盘数量」列）", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvItems = new DataGridView { Dock = DockStyle.Top, Height = 280, Tag = "editable" };
            UiHelper.StyleGrid(dgvItems, false);
            _itemTable = new DataTable();
            _itemTable.Columns.Add("明细ID", typeof(int));
            _itemTable.Columns.Add("商品编码", typeof(string));
            _itemTable.Columns.Add("商品名称", typeof(string));
            _itemTable.Columns.Add("单位", typeof(string));
            _itemTable.Columns.Add("账面数量", typeof(double));
            _itemTable.Columns.Add("实盘数量", typeof(double));
            _itemTable.Columns.Add("差异", typeof(double));
            _itemTable.Columns.Add("备注", typeof(string));
            _itemTable.Columns["实盘数量"].AllowDBNull = true;
            _itemTable.Columns["差异"].AllowDBNull = true;
            dgvItems.DataSource = _itemTable;
            ApplyItemEditability();
            dgvItems.DataBindingComplete += delegate { ApplyItemEditability(); };
            dgvItems.CellEndEdit += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0 || e.RowIndex >= _itemTable.Rows.Count) return;
                DataRow row = _itemTable.Rows[e.RowIndex];
                if (e.ColumnIndex == 5)
                {
                    string text = Convert.ToString(row["实盘数量"]);
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        row["差异"] = DBNull.Value;
                        return;
                    }
                    double actual;
                    if (!double.TryParse(text, out actual) || actual < 0)
                    {
                        row["实盘数量"] = DBNull.Value;
                        row["差异"] = DBNull.Value;
                        UiHelper.ShowError("实盘数量必须是大于等于 0 的数字。");
                        return;
                    }
                    row["差异"] = Convert.ToDouble(row["账面数量"]) - actual;
                }
            };

            Label lblHistory = new Label { Text = "历史盘点单（双击载入）", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvHistory = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgvHistory);
            dgvHistory.DoubleClick += delegate { OnLoadTake(); };

            Controls.Add(dgvHistory);
            Controls.Add(lblHistory);
            Controls.Add(dgvItems);
            Controls.Add(lblItems);
            Controls.Add(bar);
        }

        private Button B(string text, int x, EventHandler click, bool primary)
        {
            Button b = new Button { Text = text, Location = new Point(x, 14), Size = new Size(100, 34) };
            UiHelper.StyleButton(b, primary);
            b.Click += click;
            return b;
        }

        private void ApplyItemEditability()
        {
            if (dgvItems == null) return;
            dgvItems.ReadOnly = false;
            foreach (DataGridViewColumn column in dgvItems.Columns) column.ReadOnly = true;
            if (dgvItems.Columns.Count >= 8)
            {
                dgvItems.Columns[0].Visible = false;
                dgvItems.Columns[5].ReadOnly = false;
            }
        }

        private void OnPrint()
        {
            StockTakePrintData data = _itemTable.Rows.Count > 0
                ? CurrentPrintData() : SelectedHistoryPrintData();
            if (data == null)
            {
                UiHelper.ShowError("请先新建盘点，或在下方选择一条历史盘点单。");
                return;
            }

            StockTakePrintDocument document = new StockTakePrintDocument(data);
            using (PrintPreviewDialog preview = new PrintPreviewDialog())
            {
                preview.Document = document;
                preview.Text = "库存盘点表打印预览";
                preview.WindowState = FormWindowState.Maximized;
                preview.ShowDialog(this);
            }
        }

        private StockTakePrintData CurrentPrintData()
        {
            StockTake take = _currentTakeId > 0 ? StockTakeService.Get(_currentTakeId) : null;
            StockTakePrintData data = new StockTakePrintData
            {
                TakeNo = take == null ? "（保存后生成）" : take.TakeNo,
                Operator = take == null ? AuthService.CurrentUserName : take.Operator,
                Status = take == null ? "" : take.Status,
                CreatedAt = take == null ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : take.CreatedAt,
                FinishedAt = take == null ? "" : take.FinishedAt,
                Remark = take == null ? txtRemark.Text : take.Remark
            };
            foreach (DataRow row in _itemTable.Rows)
            {
                data.Items.Add(new StockTakePrintRow
                {
                    Code = row["商品编码"].ToString(),
                    ProductName = row["商品名称"].ToString(),
                    Unit = row["单位"].ToString(),
                    SystemQty = Convert.ToDouble(row["账面数量"]),
                    ActualQty = row["实盘数量"] == DBNull.Value ? 0 : Convert.ToDouble(row["实盘数量"]),
                    Difference = row["差异"] == DBNull.Value ? 0 : Convert.ToDouble(row["差异"]),
                    Remark = row["备注"] == DBNull.Value ? "" : row["备注"].ToString()
                });
            }
            return data;
        }

        private StockTakePrintData SelectedHistoryPrintData()
        {
            if (dgvHistory.CurrentRow == null || dgvHistory.CurrentRow.Index < 0) return null;
            DataTable history = dgvHistory.DataSource as DataTable;
            if (history == null || dgvHistory.CurrentRow.Index >= history.Rows.Count) return null;
            int id = Convert.ToInt32(history.Rows[dgvHistory.CurrentRow.Index]["序号"]);
            StockTake take = StockTakeService.Get(id);
            if (take == null) return null;
            StockTakePrintData data = new StockTakePrintData
            {
                TakeNo = take.TakeNo,
                Operator = take.Operator,
                Status = take.Status,
                CreatedAt = take.CreatedAt,
                FinishedAt = take.FinishedAt,
                Remark = take.Remark
            };
            foreach (StockTakeItem item in StockTakeService.GetItems(id))
            {
                data.Items.Add(new StockTakePrintRow
                {
                    Code = item.ProductCode,
                    ProductName = item.ProductName,
                    Unit = item.Unit,
                    SystemQty = item.SystemQty,
                    ActualQty = item.ActualQty,
                    Difference = item.Difference,
                    Remark = item.Remark
                });
            }
            return data;
        }

        private void LoadHistory()
        {
            dgvHistory.DataSource = StockTakeService.Search("", "", "");
        }

        private void LoadItems(int takeId)
        {
            _itemTable.Rows.Clear();
            List<StockTakeItem> items = StockTakeService.GetItems(takeId);
            foreach (StockTakeItem item in items)
            {
                _itemTable.Rows.Add(item.Id, item.ProductCode, item.ProductName, item.Unit,
                    item.SystemQty, item.ActualQty, item.Difference, item.Remark);
            }
            StockTake take = StockTakeService.Get(takeId);
            lblStatus.Text = take == null ? "" : "当前盘点单：" + take.TakeNo + "（" + take.Status + "）";
        }

        private void OnNew()
        {
            if (!UiHelper.Confirm("新建盘点将快照当前所有启用商品的系统库存，确定继续？")) return;
            try
            {
                int id = StockTakeService.Create(txtRemark.Text);
                _currentTakeId = id;
                LoadItems(id);
                foreach (DataRow row in _itemTable.Rows)
                {
                    row["实盘数量"] = DBNull.Value;
                    row["差异"] = DBNull.Value;
                }
                LoadHistory();
                UiHelper.ShowInfo("盘点单已创建，请录入实盘数量。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnLoadTake()
        {
            if (dgvHistory.CurrentRow == null) { UiHelper.ShowError("请选择盘点单。"); return; }
            int id = Convert.ToInt32(((DataTable)dgvHistory.DataSource).Rows[dgvHistory.CurrentRow.Index]["序号"]);
            _currentTakeId = id;
            LoadItems(id);
        }

        private void OnSave()
        {
            if (_currentTakeId <= 0) { UiHelper.ShowError("请先新建或选择盘点单。"); return; }
            StockTake take = StockTakeService.Get(_currentTakeId);
            if (take != null && take.Status == "已完成") { UiHelper.ShowError("已完成的盘点单不能修改。"); return; }
            List<StockTakeItem> items = new List<StockTakeItem>();
            foreach (DataRow row in _itemTable.Rows)
            {
                if (row["实盘数量"] == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(row["实盘数量"])))
                {
                    UiHelper.ShowError("请先填写所有商品的实盘数量，再保存盘点。");
                    return;
                }
                items.Add(new StockTakeItem
                {
                    Id = Convert.ToInt32(row["明细ID"]),
                    SystemQty = Convert.ToDouble(row["账面数量"]),
                    ActualQty = Convert.ToDouble(row["实盘数量"]),
                    Remark = row["备注"] == DBNull.Value ? "" : row["备注"].ToString()
                });
            }
            try { StockTakeService.SaveItems(_currentTakeId, items); UiHelper.ShowInfo("实盘数已保存。"); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnFinish()
        {
            if (_currentTakeId <= 0) { UiHelper.ShowError("请先新建或选择盘点单。"); return; }
            if (!UiHelper.Confirm("完成盘点后系统将按盘点差额调整库存并写入流水，确定继续？")) return;
            try
            {
                StockTakeService.Finish(_currentTakeId);
                LoadItems(_currentTakeId);
                LoadHistory();
                UiHelper.ShowInfo("盘点完成，库存已按盈亏调整。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnExport()
        {
            if (_currentTakeId <= 0) { UiHelper.ShowError("请先新建或选择盘点单。"); return; }
            DataTable table = StockTakeService.GetDifferenceReport(_currentTakeId);
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "盘点差异_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.Export(table, dialog.FileName, "盘点差异"); UiHelper.ShowInfo("导出成功。"); }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }
    }
}
