using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class ProductsForm : Form
    {
        private DataGridView dgv;
        private TextBox txtKeyword;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnToggle;
        private Button btnImport;
        private Button btnExport;

        public ProductsForm()
        {
            Text = "商品档案";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            InitializeControls();
            LoadData();
        }

        private void InitializeControls()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 54;
            bar.BackColor = Color.White;
            bar.Padding = new Padding(12);

            Label label = new Label(); label.Text = "关键字"; label.Location = new Point(14, 18); label.Size = new Size(50, 26);
            txtKeyword = new TextBox(); txtKeyword.Location = new Point(66, 14); txtKeyword.Size = new Size(170, 28);
            Button btnSearch = NewButton("查询", 0); btnSearch.Click += delegate(object s, EventArgs e) { LoadData(); };
            btnAdd = NewButton("新增", 1); btnAdd.Click += delegate(object s, EventArgs e) { OnEdit(false); };
            btnEdit = NewButton("修改", 2); btnEdit.Click += delegate(object s, EventArgs e) { OnEdit(true); };
            btnToggle = NewButton("停用/启用", 3); btnToggle.Click += delegate(object s, EventArgs e) { OnToggle(); };
            btnImport = NewButton("导入 Excel", 4); btnImport.Click += delegate(object s, EventArgs e) { OnImport(); };
            btnExport = NewButton("导出 Excel", 5); btnExport.Click += delegate(object s, EventArgs e) { OnExport(); };
            Button btnTemplate = NewButton("下载模板", 6); btnTemplate.Click += delegate(object s, EventArgs e) { OnTemplate(); };

            bar.Controls.Add(label); bar.Controls.Add(txtKeyword); bar.Controls.Add(btnSearch);
            bar.Controls.Add(btnAdd); bar.Controls.Add(btnEdit); bar.Controls.Add(btnToggle);
            bar.Controls.Add(btnImport); bar.Controls.Add(btnExport); bar.Controls.Add(btnTemplate);

            dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            UiHelper.StyleGrid(dgv);
            dgv.DoubleClick += delegate(object s, EventArgs e) { OnEdit(true); };

            Controls.Add(dgv);
            Controls.Add(bar);
        }

        private Button NewButton(string text, int index)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(250 + index * 100, 12);
            button.Size = new Size(94, 32);
            UiHelper.StyleButton(button, index == 1);
            return button;
        }

        private void LoadData()
        {
            dgv.DataSource = ProductRepository.Search(txtKeyword.Text);
        }

        private int SelectedId()
        {
            if (dgv.CurrentRow == null) return 0;
            return Convert.ToInt32(dgv.CurrentRow.Cells["序号"].Value);
        }

        private void OnEdit(bool isEdit)
        {
            int id = SelectedId();
            Product product = new Product();
            product.Enabled = true;
            if (isEdit)
            {
                if (id == 0) { UiHelper.ShowError("请选择商品。"); return; }
                DataRow row = ((DataTable)dgv.DataSource).Select("[序号]=" + id.ToString())[0];
                product.Id = id;
                product.Code = Convert.ToString(row["商品编码"]);
                product.Name = Convert.ToString(row["商品名称"]);
                product.Spec = Convert.ToString(row["规格"]);
                product.Unit = Convert.ToString(row["单位"]);
                product.Category = Convert.ToString(row["分类"]);
                product.Cost = row.Table.Columns.Contains("成本价") && row["成本价"] != DBNull.Value ? Convert.ToDouble(row["成本价"]) : 0;
                product.Price = row.Table.Columns.Contains("售价") && row["售价"] != DBNull.Value ? Convert.ToDouble(row["售价"]) : 0;
                product.WarningStock = row.Table.Columns.Contains("预警值") && row["预警值"] != DBNull.Value ? Convert.ToDouble(row["预警值"]) : 0;
            }

            ProductDialog dialog = new ProductDialog(product, isEdit);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                product.Code = dialog.Code;
                product.Name = dialog.ProductName;
                product.Spec = dialog.Spec;
                product.Unit = dialog.Unit;
                product.Category = dialog.Category;
                product.Cost = dialog.Cost;
                product.Price = dialog.Price;
                product.WarningStock = dialog.WarningStock;
                ProductService.Save(product, !isEdit);
                LoadData();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnToggle()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择商品。"); return; }
            DataRow row = ((DataTable)dgv.DataSource).Select("[序号]=" + id.ToString())[0];
            bool enabled = Convert.ToInt32(row["启用"]) == 1;
            if (!UiHelper.Confirm("确定要" + (enabled ? "停用" : "启用") + "该商品吗？")) return;
            try
            {
                ProductService.SetEnabled(id, !enabled);
                LoadData();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnImport()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Excel 文件|*.xls;*.xlsx";
            dialog.Title = "选择商品资料文件（首行为表头：编码、名称、规格、单位、分类）";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                DataTable table = ExcelImportExportService.ImportProducts(dialog.FileName);
                int count = ProductService.ImportFromTable(table);
                UiHelper.ShowInfo("导入完成，成功 " + count + " 条。");
                LoadData();
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex);
                UiHelper.ShowError("导入失败：" + ex.Message);
            }
        }

        private void OnExport()
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Excel 文件|*.xlsx";
            dialog.FileName = "商品档案_" + DateTime.Now.ToString("yyyyMMdd") + ".xlsx";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ExcelImportExportService.Export(ProductRepository.Search(""), dialog.FileName, "商品档案");
                UiHelper.ShowInfo("导出成功：" + dialog.FileName);
            }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }

        private void OnTemplate()
        {
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "商品档案-导入模板.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ExcelImportExportService.DownloadTemplate(dialog.FileName, "商品档案",
                    new[] { "编码", "名称", "规格", "单位", "分类" },
                    new[] { "P001", "A4复印纸", "70g 500张/包", "包", "办公用品" });
                UiHelper.ShowInfo("模板已下载。");
            }
            catch (Exception ex) { UiHelper.ShowError("生成模板失败：" + ex.Message); }
        }
    }

    internal class ProductDialog : Form
    {
        private TextBox txtCode;
        private TextBox txtName;
        private TextBox txtSpec;
        private TextBox txtUnit;
        private TextBox txtCategory;
        private TextBox txtCost;
        private TextBox txtPrice;
        private TextBox txtWarning;

        public string Code { get { return txtCode.Text.Trim(); } }
        public new string ProductName { get { return txtName.Text.Trim(); } }
        public string Spec { get { return txtSpec.Text.Trim(); } }
        public string Unit { get { return txtUnit.Text.Trim(); } }
        public string Category { get { return txtCategory.Text.Trim(); } }
        public double Cost { get { double v; double.TryParse(txtCost.Text, out v); return v; } }
        public double Price { get { double v; double.TryParse(txtPrice.Text, out v); return v; } }
        public double WarningStock { get { double v; double.TryParse(txtWarning.Text, out v); return v; } }

        public ProductDialog(Product product, bool isEdit)
        {
            Text = isEdit ? "修改商品" : "新增商品";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(400, 420);
            BackColor = UiHelper.Surface;

            string[] labels = { "商品编码 *", "商品名称 *", "规格", "单位", "分类", "成本价", "售价", "单独预警值" };
            TextBox[] inputs = new TextBox[8];
            for (int i = 0; i < labels.Length; i++)
            {
                Label label = new Label();
                label.Text = labels[i];
                label.Location = new Point(24, 18 + i * 44);
                label.Size = new Size(90, 26);
                label.ForeColor = UiHelper.TextMain;
                inputs[i] = new TextBox();
                inputs[i].Location = new Point(120, 14 + i * 44);
                inputs[i].Size = new Size(250, 28);
                Controls.Add(label);
                Controls.Add(inputs[i]);
            }
            Controls.Add(new Label { Text = "0 或留空表示使用设置中的全局预警阈值", Location = new Point(24, 340), Size = new Size(350, 26), ForeColor = UiHelper.Secondary });
            txtCode = inputs[0]; txtName = inputs[1]; txtSpec = inputs[2]; txtUnit = inputs[3]; txtCategory = inputs[4];
            txtCost = inputs[5]; txtPrice = inputs[6]; txtWarning = inputs[7];
            txtCode.Text = product.Code; txtName.Text = product.Name; txtSpec.Text = product.Spec;
            txtUnit.Text = product.Unit; txtCategory.Text = product.Category;
            txtCost.Text = product.Cost.ToString("0.##"); txtPrice.Text = product.Price.ToString("0.##");
            txtWarning.Text = product.WarningStock.ToString("0.##");

            Button ok = new Button(); ok.Text = "确定"; ok.Location = new Point(120, 372); ok.Size = new Size(110, 32);
            Button cancel = new Button(); cancel.Text = "取消"; cancel.Location = new Point(250, 372); cancel.Size = new Size(110, 32);
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate(object s, EventArgs e)
            {
                if (Code.Length == 0 || ProductName.Length == 0) { UiHelper.ShowError("请填写商品编码和名称。"); return; }
                DialogResult = DialogResult.OK; Close();
            };
            cancel.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(ok); Controls.Add(cancel);
        }
    }
}
