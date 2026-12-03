using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class ReportForm : Form
    {
        private DateTimePicker dtFrom;
        private DateTimePicker dtTo;
        private TextBox txtKeyword;
        private TabControl tabs;
        private DataGridView dgvLedger;
        private DataGridView dgvFlow;
        private DataGridView dgvSummary;
        private DataGridView dgvDeptConsume;
        private Label lblHint;

        public ReportForm()
        {
            Text = "统计报表";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            InitializeControls();
            LoadAll();
        }

        private void InitializeControls()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 54;
            bar.BackColor = Color.White;
            Label l1 = new Label(); l1.Text = "从"; l1.Location = new Point(16, 18); l1.Size = new Size(24, 26);
            dtFrom = new DateTimePicker(); dtFrom.Location = new Point(42, 14); dtFrom.Size = new Size(120, 28);
            dtFrom.Format = DateTimePickerFormat.Short;
            dtFrom.MinDate = new DateTime(2000, 1, 1);
            dtFrom.MaxDate = new DateTime(2099, 12, 31);
            dtFrom.Value = DateTime.Today.AddMonths(-1);
            Label l2 = new Label(); l2.Text = "到"; l2.Location = new Point(174, 18); l2.Size = new Size(24, 26);
            dtTo = new DateTimePicker(); dtTo.Location = new Point(200, 14); dtTo.Size = new Size(120, 28);
            dtTo.Format = DateTimePickerFormat.Short;
            dtTo.MinDate = new DateTime(2000, 1, 1);
            dtTo.MaxDate = new DateTime(2099, 12, 31);
            dtTo.Value = DateTime.Today;
            txtKeyword = new TextBox(); txtKeyword.Location = new Point(340, 14); txtKeyword.Size = new Size(180, 28);
            Button btnSearch = new Button(); btnSearch.Text = "查询"; btnSearch.Location = new Point(540, 12); btnSearch.Size = new Size(90, 32);
            UiHelper.StyleButton(btnSearch, true);
            btnSearch.Click += delegate(object s, EventArgs e) { LoadAll(); };
            Button btnExport = new Button(); btnExport.Text = "导出 Excel"; btnExport.Location = new Point(650, 12); btnExport.Size = new Size(110, 32);
            UiHelper.StyleButton(btnExport, false);
            btnExport.Click += delegate(object s, EventArgs e) { OnExport(); };
            bar.Controls.Add(l1); bar.Controls.Add(dtFrom); bar.Controls.Add(l2); bar.Controls.Add(dtTo);
            bar.Controls.Add(txtKeyword); bar.Controls.Add(btnSearch); bar.Controls.Add(btnExport);

            lblHint = new Label(); lblHint.Text = "";
            lblHint.Dock = DockStyle.Bottom; lblHint.Height = 30; lblHint.Padding = new Padding(14, 6, 0, 0);
            lblHint.ForeColor = UiHelper.TextMain;

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            TabPage page1 = new TabPage("库存台账");
            TabPage page2 = new TabPage("出入库流水");
            TabPage page3 = new TabPage("期间汇总");
            TabPage page4 = new TabPage("部门消耗");
            dgvLedger = NewGrid(); dgvFlow = NewGrid(); dgvSummary = NewGrid(); dgvDeptConsume = NewGrid();
            page1.Controls.Add(dgvLedger); page2.Controls.Add(dgvFlow); page3.Controls.Add(dgvSummary); page4.Controls.Add(dgvDeptConsume);
            tabs.TabPages.Add(page1); tabs.TabPages.Add(page2); tabs.TabPages.Add(page3); tabs.TabPages.Add(page4);

            Controls.Add(tabs);
            Controls.Add(bar);
            Controls.Add(lblHint);
        }

        private DataGridView NewGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            UiHelper.StyleGrid(grid);
            return grid;
        }

        private string FromDate { get { return dtFrom.Value.ToString("yyyy-MM-dd"); } }
        private string ToDate { get { return dtTo.Value.ToString("yyyy-MM-dd"); } }

        private void LoadAll()
        {
            dgvLedger.DataSource = ReportService.GetLedger(txtKeyword.Text);
            dgvFlow.DataSource = ReportService.GetFlow(FromDate, ToDate, txtKeyword.Text);
            dgvSummary.DataSource = ReportService.GetSummary(FromDate, ToDate);
            dgvDeptConsume.DataSource = ReportService.GetDepartmentConsumption(FromDate, ToDate);
            lblHint.Text = "共 " + ((DataTable)dgvLedger.DataSource).Rows.Count + " 种商品，" +
                           ((DataTable)dgvFlow.DataSource).Rows.Count + " 条流水";
        }

        private void OnExport()
        {
            DataGridView grid;
            string name;
            switch (tabs.SelectedIndex)
            {
                case 0: grid = dgvLedger; name = "库存台账"; break;
                case 1: grid = dgvFlow; name = "出入库流水"; break;
                case 2: grid = dgvSummary; name = "期间汇总"; break;
                default: grid = dgvDeptConsume; name = "部门消耗"; break;
            }
            DataTable table = grid.DataSource as DataTable;
            if (table == null) { UiHelper.ShowError("没有可导出的数据。"); return; }
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Excel 文件|*.xlsx";
            dialog.FileName = name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ExcelImportExportService.Export(table, dialog.FileName, name);
                UiHelper.ShowInfo("导出成功：" + dialog.FileName);
            }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }
    }
}
