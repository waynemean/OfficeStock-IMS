using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.UI
{
    /// <summary>
    /// 商品选择弹窗：按编码/名称/规格搜索，显示库存与缩略图占位，支持多选，预留扫码输入。
    /// </summary>
    internal class ProductSelectorDialog : Form
    {
        private TextBox txtKeyword;
        private TextBox txtScan;
        private DataGridView dgv;
        private Label lblSelected;
        private readonly HashSet<int> _selected = new HashSet<int>();
        private bool _multiSelect;

        public List<SelectedProduct> SelectedItems { get; private set; }

        public ProductSelectorDialog(bool multiSelect)
        {
            _multiSelect = multiSelect;
            SelectedItems = new List<SelectedProduct>();
            Text = "选择商品";
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(860, 540);
            MinimumSize = new Size(700, 420);
            BackColor = UiHelper.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = UiHelper.Surface, Padding = new Padding(12) };
            bar.Tag = "card";
            Label lbl = new Label { Text = "搜索", Location = new Point(14, 18), Size = new Size(46, 24), ForeColor = UiHelper.TextMain };
            txtKeyword = new TextBox { Location = new Point(64, 14), Size = new Size(220, 28) };
            txtKeyword.TextChanged += delegate { LoadData(); };
            Button btnSearch = UiButton("查询", 300);
            btnSearch.Click += delegate { LoadData(); };
            Label lblScan = new Label { Text = "扫码", Location = new Point(410, 18), Size = new Size(46, 24), ForeColor = UiHelper.TextMain };
            txtScan = new TextBox { Location = new Point(460, 14), Size = new Size(170, 28) };
            txtScan.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { txtKeyword.Text = txtScan.Text.Trim(); LoadData(); e.Handled = true; }
            };
            Button btnClear = UiButton("清空", 650);
            btnClear.Click += delegate { txtKeyword.Text = ""; txtScan.Text = ""; _selected.Clear(); LoadData(); UpdateSelected(); };
            bar.Controls.Add(lbl); bar.Controls.Add(txtKeyword); bar.Controls.Add(btnSearch);
            bar.Controls.Add(lblScan); bar.Controls.Add(txtScan); bar.Controls.Add(btnClear);

            dgv = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgv);
            dgv.Columns.Add(new DataGridViewImageColumn { Name = "图片", HeaderText = "图片", Width = 46, ImageLayout = DataGridViewImageCellLayout.Zoom });
            dgv.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) ToggleRow(e.RowIndex); };
            dgv.CellClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == dgv.Columns.Count - 1) ToggleRow(e.RowIndex);
            };

            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = UiHelper.Surface, Padding = new Padding(12) };
            bottom.Tag = "card";
            lblSelected = new Label { Text = "已选商品(0)", Location = new Point(14, 16), Size = new Size(200, 26), ForeColor = UiHelper.Primary, Font = new Font("微软雅黑", 10, FontStyle.Bold) };
            Button btnOk = UiButton("选好了", 720, true);
            btnOk.Click += OnOk;
            Button btnCancel = UiButton("取消", 816);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            bottom.Controls.Add(lblSelected); bottom.Controls.Add(btnOk); bottom.Controls.Add(btnCancel);

            Controls.Add(dgv); Controls.Add(bar); Controls.Add(bottom);
        }

        private Button UiButton(string text, int x, bool primary = false)
        {
            Button b = new Button { Text = text, Location = new Point(x, 12), Size = new Size(88, 32) };
            UiHelper.StyleButton(b, primary);
            return b;
        }

        private static Image _placeholder;

        private static Image Placeholder()
        {
            if (_placeholder == null)
            {
                Bitmap bitmap = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(UiHelper.Surface);
                    using (Pen pen = new Pen(UiHelper.Secondary, 2)) g.DrawRectangle(pen, 5, 5, 22, 22);
                }
                _placeholder = bitmap;
            }
            return _placeholder;
        }

        private void LoadData()
        {
            DataTable table = ProductRepository.SearchForSelector(txtKeyword.Text.Trim());
            dgv.Rows.Clear();
            dgv.Columns.Clear();
            dgv.Columns.Add(new DataGridViewImageColumn { Name = "图片", HeaderText = "图片", Width = 46, ImageLayout = DataGridViewImageCellLayout.Zoom });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "编码", Width = 110 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "名称", Width = 180 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "规格", Width = 100 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "单位", Width = 60 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "库存", Width = 80 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "成本价", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "操作", Width = 60 });
            foreach (DataRow row in table.Rows)
            {
                int id = Convert.ToInt32(row["Id"]);
                Image img = row["ImagePath"] == DBNull.Value || string.IsNullOrEmpty(row["ImagePath"].ToString())
                    ? Placeholder() : LoadImage(row["ImagePath"].ToString());
                string spec = row["Spec"] == DBNull.Value ? "" : row["Spec"].ToString();
                string unit = row["Unit"] == DBNull.Value ? "" : row["Unit"].ToString();
                double cost = row["Cost"] == DBNull.Value ? 0 : Convert.ToDouble(row["Cost"]);
                double stock = Convert.ToDouble(row["Stock"]);
                dgv.Rows.Add(img, row["Code"].ToString(), row["Name"].ToString(), spec, unit,
                    stock.ToString("0.##"), cost.ToString("0.##"), _selected.Contains(id) ? "已选" : "选择");
                dgv.Rows[dgv.Rows.Count - 1].Tag = id;
            }
            UiHelper.StyleGrid(dgv);
            dgv.ReadOnly = false;
        }

        private Image LoadImage(string path)
        {
            try { return Image.FromFile(path); }
            catch { return Placeholder(); }
        }

        private void ToggleRow(int rowIndex)
        {
            DataGridViewRow row = dgv.Rows[rowIndex];
            if (row.Tag == null) return;
            int id = Convert.ToInt32(row.Tag);
            if (_selected.Contains(id)) _selected.Remove(id);
            else { if (!_multiSelect) _selected.Clear(); _selected.Add(id); }
            LoadData();
            UpdateSelected();
        }

        private void UpdateSelected()
        {
            lblSelected.Text = "已选商品(" + _selected.Count + ")";
        }

        private void OnOk(object sender, EventArgs e)
        {
            if (_selected.Count == 0) { UiHelper.ShowError("请至少选择一个商品。"); return; }
            DataTable table = ProductRepository.SearchForSelector(txtKeyword.Text.Trim());
            foreach (DataRow row in table.Rows)
            {
                int id = Convert.ToInt32(row["Id"]);
                if (!_selected.Contains(id)) continue;
                SelectedItems.Add(new SelectedProduct
                {
                    ProductId = id,
                    Code = row["Code"].ToString(),
                    Name = row["Name"].ToString(),
                    Cost = row["Cost"] == DBNull.Value ? 0 : Convert.ToDouble(row["Cost"])
                });
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal class SelectedProduct
    {
        public int ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public double Cost { get; set; }
    }
}
