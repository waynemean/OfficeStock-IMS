using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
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
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = UiHelper.Surface, Tag = "card" };
            bar.Controls.Add(new Label { Text = "备注", Location = new Point(14, 18), Size = new Size(50, 26), ForeColor = UiHelper.TextMain });
            txtRemark = new TextBox { Location = new Point(68, 14), Size = new Size(220, 28) };
            bar.Controls.Add(txtRemark);
            bar.Controls.Add(B("新建盘点", 310, delegate { OnNew(); }, true));
            bar.Controls.Add(B("保存实盘数", 420, delegate { OnSave(); }, false));
            bar.Controls.Add(B("完成盘点", 530, delegate { OnFinish(); }, true));
            bar.Controls.Add(B("导出差异", 640, delegate { OnExport(); }, false));
            lblStatus = new Label { Location = new Point(760, 18), Size = new Size(200, 26), ForeColor = UiHelper.Secondary, Font = new Font("微软雅黑", 9) };
            bar.Controls.Add(lblStatus);

            Label lblItems = new Label { Text = "盘点明细（直接修改「实盘数量」列）", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvItems = new DataGridView { Dock = DockStyle.Top, Height = 280 };
            UiHelper.StyleGrid(dgvItems);
            _itemTable = new DataTable();
            _itemTable.Columns.Add("明细ID", typeof(int));
            _itemTable.Columns.Add("商品编码", typeof(string));
            _itemTable.Columns.Add("商品名称", typeof(string));
            _itemTable.Columns.Add("单位", typeof(string));
            _itemTable.Columns.Add("账面数量", typeof(double));
            _itemTable.Columns.Add("实盘数量", typeof(double));
            _itemTable.Columns.Add("差异", typeof(double));
            _itemTable.Columns.Add("备注", typeof(string));
            dgvItems.DataSource = _itemTable;
            if (dgvItems.Columns.Count >= 8)
            {
                dgvItems.Columns[0].Visible = false;
                dgvItems.Columns[5].ReadOnly = false;
                dgvItems.Columns[7].ReadOnly = false;
            }
            dgvItems.CellEndEdit += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0 || e.RowIndex >= _itemTable.Rows.Count) return;
                DataRow row = _itemTable.Rows[e.RowIndex];
                if (e.ColumnIndex == 5)
                {
                    double actual;
                    if (!double.TryParse(Convert.ToString(row["实盘数量"]), out actual) || actual < 0)
                    {
                        row["实盘数量"] = row["账面数量"];
                        UiHelper.ShowError("实盘数量必须是大于等于 0 的数字。");
                    }
                    row["差异"] = Convert.ToDouble(row["实盘数量"]) - Convert.ToDouble(row["账面数量"]);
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
                items.Add(new StockTakeItem
                {
                    Id = Convert.ToInt32(row["明细ID"]),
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
            if (!UiHelper.Confirm("完成盘点后系统将按「实盘 - 账面」差额调整库存并写入流水，确定继续？")) return;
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
