using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>采购入库：选择供应商与商品，录入入库数量与成本价，保存后增加库存并形成应付账款。</summary>
    public partial class StockInOutForm : Form
    {
        private ComboBox cmbSupplier;
        private ComboBox cmbProduct;
        private TextBox txtQuantity;
        private TextBox txtUnitCost;
        private TextBox txtRemark;
        private Label lblBalance;
        private DataGridView dgvHistory;

        public StockInOutForm()
        {
            Text = "采购入库";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            SupplierRepository.EnsureSeed();
            InitializeControls();
            LoadProducts();
            LoadSuppliers();
            LoadHistory();
        }

        private void InitializeControls()
        {
            Panel form = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = UiHelper.Surface, Tag = "card", Padding = new Padding(16) };

            Label l1 = new Label { Text = "供应商", Location = new Point(18, 20), Size = new Size(70, 26) };
            cmbSupplier = new ComboBox { Location = new Point(90, 16), Size = new Size(180, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            form.Controls.Add(l1); form.Controls.Add(cmbSupplier);

            Label l2 = new Label { Text = "商品", Location = new Point(292, 20), Size = new Size(50, 26) };
            cmbProduct = new ComboBox { Location = new Point(346, 16), Size = new Size(220, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            cmbProduct.SelectedIndexChanged += delegate { UpdateBalance(); };
            form.Controls.Add(l2); form.Controls.Add(cmbProduct);

            Label l3 = new Label { Text = "数量", Location = new Point(18, 62), Size = new Size(70, 26) };
            txtQuantity = new TextBox { Location = new Point(90, 58), Size = new Size(110, 28) };
            form.Controls.Add(l3); form.Controls.Add(txtQuantity);

            Label l4 = new Label { Text = "成本价", Location = new Point(222, 62), Size = new Size(60, 26) };
            txtUnitCost = new TextBox { Location = new Point(292, 58), Size = new Size(100, 28), Text = "0" };
            form.Controls.Add(l4); form.Controls.Add(txtUnitCost);

            Label l5 = new Label { Text = "备注", Location = new Point(418, 62), Size = new Size(50, 26) };
            txtRemark = new TextBox { Location = new Point(472, 58), Size = new Size(280, 28) };
            form.Controls.Add(l5); form.Controls.Add(txtRemark);

            lblBalance = new Label { Text = "当前库存：--", Location = new Point(18, 104), Size = new Size(300, 26), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            form.Controls.Add(lblBalance);

            Button btnSubmit = new Button { Text = "保存入库单", Location = new Point(620, 102), Size = new Size(120, 34) };
            UiHelper.StyleButton(btnSubmit, true);
            btnSubmit.Click += delegate { OnSubmit(); };
            form.Controls.Add(btnSubmit);

            Button btnClear = new Button { Text = "清空", Location = new Point(752, 102), Size = new Size(90, 34) };
            UiHelper.StyleButton(btnClear, false);
            btnClear.Click += delegate { txtQuantity.Text = ""; txtUnitCost.Text = "0"; txtRemark.Text = ""; };
            form.Controls.Add(btnClear);

            Label tip = new Label { Text = "最近入库流水", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvHistory = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgvHistory);

            Controls.Add(dgvHistory);
            Controls.Add(tip);
            Controls.Add(form);
        }

        private void LoadProducts()
        {
            DataTable table = DbHelper.Query(
                "SELECT p.Id,p.Code,p.Name,p.Spec,p.Unit,p.Cost,IFNULL(b.Quantity,0) AS Stock " +
                "FROM Products p LEFT JOIN InventoryBalances b ON p.Id=b.ProductId " +
                "WHERE p.Enabled=1 ORDER BY p.Code");
            cmbProduct.DataSource = table;
            cmbProduct.DisplayMember = "Name";
            cmbProduct.ValueMember = "Id";
            cmbProduct.SelectedIndex = -1;
        }

        private void LoadSuppliers()
        {
            cmbSupplier.DataSource = SupplierRepository.GetAll(true);
        }

        private void LoadHistory()
        {
            dgvHistory.DataSource = StockRepository.GetTransactions("入库", "", "", "", 100);
        }

        private int SelectedProductId()
        {
            return cmbProduct.SelectedValue == null ? 0 : Convert.ToInt32(cmbProduct.SelectedValue);
        }

        private void UpdateBalance()
        {
            int id = SelectedProductId();
            if (id == 0) { lblBalance.Text = "当前库存：--"; return; }
            DataRowView row = cmbProduct.SelectedItem as DataRowView;
            double stock = row == null ? StockRepository.GetBalance(id) : Convert.ToDouble(row["Stock"]);
            lblBalance.Text = "当前库存：" + stock.ToString("0.##");
            if (row != null && row["Cost"] != DBNull.Value) txtUnitCost.Text = Convert.ToDouble(row["Cost"]).ToString("0.##");
        }

        private void OnSubmit()
        {
            if (cmbSupplier.SelectedValue == null) { UiHelper.ShowError("请选择供应商。"); return; }
            int id = SelectedProductId();
            if (id == 0) { UiHelper.ShowError("请选择商品。"); return; }
            if (!ValidationHelper.IsPositiveNumber(txtQuantity.Text))
            { UiHelper.ShowError("数量必须是大于 0 的数字。"); return; }
            double quantity = Convert.ToDouble(txtQuantity.Text);
            double cost;
            if (!double.TryParse(txtUnitCost.Text, out cost) || cost < 0)
            { UiHelper.ShowError("成本价必须是大于等于 0 的数字。"); return; }
            int supplierId = Convert.ToInt32(cmbSupplier.SelectedValue);
            try
            {
                double after = StockService.PurchaseIn(id, quantity, cost, supplierId, txtRemark.Text);
                UiHelper.ShowInfo("入库成功，结存：" + after.ToString("0.##"));
                txtQuantity.Text = "";
                txtRemark.Text = "";
                LoadProducts();
                UpdateBalance();
                LoadHistory();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }
    }
}
