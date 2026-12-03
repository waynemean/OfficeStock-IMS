using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;

namespace InventoryManager.UI
{
    public partial class StockQueryForm : Form
    {
        private DataGridView dgvStock;
        private DataGridView dgvFlow;
        private TextBox txtKeyword;

        public StockQueryForm()
        {
            Text = "库存查询";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            InitializeControls();
            LoadStock();
        }

        private void InitializeControls()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 54;
            bar.BackColor = Color.White;
            Label label = new Label(); label.Text = "商品编码 / 名称 / 分类";
            label.Location = new Point(16, 18); label.Size = new Size(160, 26);
            txtKeyword = new TextBox(); txtKeyword.Location = new Point(180, 14); txtKeyword.Size = new Size(220, 28);
            Button btnSearch = new Button(); btnSearch.Text = "查询"; btnSearch.Location = new Point(420, 12); btnSearch.Size = new Size(90, 32);
            UiHelper.StyleButton(btnSearch, true);
            btnSearch.Click += delegate(object s, EventArgs e) { LoadStock(); };
            bar.Controls.Add(label); bar.Controls.Add(txtKeyword); bar.Controls.Add(btnSearch);

            Label titleStock = new Label(); titleStock.Text = "当前库存";
            titleStock.Dock = DockStyle.Top; titleStock.Height = 28; titleStock.Padding = new Padding(14, 6, 0, 0);
            titleStock.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            titleStock.ForeColor = UiHelper.Primary;

            dgvStock = new DataGridView();
            dgvStock.Dock = DockStyle.Top;
            dgvStock.Height = 260;
            UiHelper.StyleGrid(dgvStock);
            dgvStock.SelectionChanged += delegate(object s, EventArgs e) { LoadFlow(); };

            Label titleFlow = new Label(); titleFlow.Text = "选中商品的出入库流水";
            titleFlow.Dock = DockStyle.Top; titleFlow.Height = 28; titleFlow.Padding = new Padding(14, 6, 0, 0);
            titleFlow.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            titleFlow.ForeColor = UiHelper.Primary;

            dgvFlow = new DataGridView();
            dgvFlow.Dock = DockStyle.Fill;
            UiHelper.StyleGrid(dgvFlow);

            Controls.Add(dgvFlow);
            Controls.Add(titleFlow);
            Controls.Add(dgvStock);
            Controls.Add(titleStock);
            Controls.Add(bar);
        }

        private void LoadStock()
        {
            dgvStock.DataSource = StockRepository.GetBalances(txtKeyword.Text);
        }

        private void LoadFlow()
        {
            if (dgvStock.CurrentRow == null)
            {
                dgvFlow.DataSource = null;
                return;
            }
            string code = Convert.ToString(dgvStock.CurrentRow.Cells["商品编码"].Value);
            dgvFlow.DataSource = StockRepository.GetTransactions("", "", "", code, 200);
        }
    }
}
