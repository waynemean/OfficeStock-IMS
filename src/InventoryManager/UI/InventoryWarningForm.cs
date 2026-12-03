using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;

namespace InventoryManager.UI
{
    /// <summary>库存预警：显示库存低于或等于预警值的商品，红色缺货、黄色偏低。</summary>
    public partial class InventoryWarningForm : Form
    {
        private DataGridView dgv;
        private Label lblSummary;

        public InventoryWarningForm()
        {
            Text = "库存预警";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            BuildUi();
            LoadData();
            StockWarningSettings.ThresholdChanged += delegate { LoadData(); };
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiHelper.Surface };
            bar.Tag = "card";
            lblSummary = new Label { Text = "预警商品：0 项", Location = new Point(20, 17), Size = new Size(240, 26),
                ForeColor = UiHelper.Danger, Font = new Font("微软雅黑", 11, FontStyle.Bold) };
            bar.Controls.Add(lblSummary);
            bar.Controls.Add(new Label { Text = "商品单独阈值优先，否则使用「设置 → 库存预警」中的全局阈值", Location = new Point(300, 17), Size = new Size(560, 26), ForeColor = UiHelper.Secondary });

            dgv = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgv);
            dgv.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (dgv.Columns[e.ColumnIndex].HeaderText == "状态" && e.Value != null)
                {
                    if (e.Value.ToString() == "缺货") { e.CellStyle.ForeColor = UiHelper.Danger; e.CellStyle.BackColor = Color.FromArgb(255, 235, 235); }
                    else { e.CellStyle.ForeColor = UiHelper.Warning; e.CellStyle.BackColor = Color.FromArgb(255, 248, 225); }
                    e.CellStyle.Font = new Font("微软雅黑", 10, FontStyle.Bold);
                }
            };

            Controls.Add(dgv);
            Controls.Add(bar);
        }

        private void LoadData()
        {
            DataTable table = ProductRepository.GetLowStock();
            dgv.DataSource = table;
            lblSummary.Text = "预警商品：" + table.Rows.Count + " 项";
        }
    }
}
