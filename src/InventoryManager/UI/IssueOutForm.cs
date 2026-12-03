using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>部门领用：选择部门与商品，录入领用明细，保存后立即扣减库存。</summary>
    public partial class IssueOutForm : Form
    {
        private ComboBox cboDepartment;
        private DataGridView dgvItems;
        private ComboBox cboProduct;
        private TextBox txtQuantity;
        private ComboBox cboReceiver;
        private TextBox txtRemark;
        private Label lblBalance;
        private DataGridView dgvHistory;
        private DataTable _itemTable;

        public IssueOutForm()
        {
            Text = "部门领用";
            BackColor = UiHelper.Background;
            ClientSize = new Size(980, 660);
            DepartmentRepository.EnsureSeed();
            BuildUi();
            LoadProducts();
            LoadDepartments();
            LoadReceivers();
            LoadHistory();
        }

        private void BuildUi()
        {
            Panel form = new Panel { Dock = DockStyle.Top, Height = 132, BackColor = UiHelper.Surface, Tag = "card" };
            form.Controls.Add(new Label { Text = "领用部门", Location = new Point(18, 18), Size = new Size(70, 26), ForeColor = UiHelper.TextMain });
            cboDepartment = new ComboBox { Location = new Point(92, 14), Size = new Size(180, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            form.Controls.Add(cboDepartment);

            form.Controls.Add(new Label { Text = "商品", Location = new Point(292, 18), Size = new Size(50, 26), ForeColor = UiHelper.TextMain });
            cboProduct = new ComboBox { Location = new Point(346, 14), Size = new Size(230, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            cboProduct.SelectedIndexChanged += delegate { UpdateBalance(); };
            form.Controls.Add(cboProduct);

            form.Controls.Add(new Label { Text = "数量", Location = new Point(596, 18), Size = new Size(50, 26), ForeColor = UiHelper.TextMain });
            txtQuantity = new TextBox { Location = new Point(650, 14), Size = new Size(90, 28) };
            form.Controls.Add(txtQuantity);

            Button btnAdd = new Button { Text = "添加明细", Location = new Point(756, 12), Size = new Size(100, 32) };
            UiHelper.StyleButton(btnAdd, false);
            btnAdd.Click += delegate { OnAddItem(); };
            form.Controls.Add(btnAdd);

            form.Controls.Add(new Label { Text = "领用人", Location = new Point(18, 58), Size = new Size(70, 26), ForeColor = UiHelper.TextMain });
            cboReceiver = new ComboBox { Location = new Point(92, 54), Size = new Size(180, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            form.Controls.Add(cboReceiver);

            form.Controls.Add(new Label { Text = "备注", Location = new Point(292, 58), Size = new Size(50, 26), ForeColor = UiHelper.TextMain });
            txtRemark = new TextBox { Location = new Point(346, 54), Size = new Size(500, 28) };
            form.Controls.Add(txtRemark);

            lblBalance = new Label { Text = "当前库存：--", Location = new Point(18, 98), Size = new Size(300, 26), ForeColor = UiHelper.Primary, Font = new Font("微软雅黑", 10, FontStyle.Bold) };
            form.Controls.Add(lblBalance);

            Button btnPrint = new Button { Text = "打印", Location = new Point(626, 92), Size = new Size(120, 34) };
            UiHelper.StyleButton(btnPrint, true);
            btnPrint.Click += delegate { OnPrint(); };
            form.Controls.Add(btnPrint);

            Button btnSubmit = new Button { Text = "保存领用单", Location = new Point(756, 92), Size = new Size(120, 34) };
            UiHelper.StyleButton(btnSubmit, true);
            btnSubmit.Click += delegate { OnSubmit(); };
            form.Controls.Add(btnSubmit);

            Label lblItems = new Label { Text = "本次领用明细", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvItems = new DataGridView { Dock = DockStyle.Top, Height = 180 };
            UiHelper.StyleGrid(dgvItems);
            _itemTable = new DataTable();
            _itemTable.Columns.Add("产品ID", typeof(int));
            _itemTable.Columns.Add("商品编码", typeof(string));
            _itemTable.Columns.Add("商品名称", typeof(string));
            _itemTable.Columns.Add("规格", typeof(string));
            _itemTable.Columns.Add("单位", typeof(string));
            _itemTable.Columns.Add("数量", typeof(double));
            _itemTable.Columns.Add("当前库存", typeof(double));
            dgvItems.DataSource = _itemTable;
            if (dgvItems.Columns.Count > 0) dgvItems.Columns[0].Visible = false;
            dgvItems.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && e.RowIndex < _itemTable.Rows.Count)
                {
                    _itemTable.Rows.RemoveAt(e.RowIndex);
                }
            };

            Label lblHistory = new Label { Text = "历史领用单（双击查看明细）", Dock = DockStyle.Top, Height = 28, Padding = new Padding(14, 6, 0, 0), Font = new Font("微软雅黑", 10, FontStyle.Bold), ForeColor = UiHelper.Primary };
            dgvHistory = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgvHistory);
            dgvHistory.DoubleClick += delegate { OnViewDetail(); };

            Controls.Add(dgvHistory);
            Controls.Add(lblHistory);
            Controls.Add(dgvItems);
            Controls.Add(lblItems);
            Controls.Add(form);
        }

        private void LoadProducts()
        {
            DataTable table = DbHelper.Query(
                "SELECT p.Id,p.Code,p.Name,p.Spec,p.Unit,IFNULL(b.Quantity,0) AS Stock " +
                "FROM Products p LEFT JOIN InventoryBalances b ON p.Id=b.ProductId " +
                "WHERE p.Enabled=1 ORDER BY p.Code");
            cboProduct.DataSource = table;
            cboProduct.DisplayMember = "Name";
            cboProduct.ValueMember = "Id";
            cboProduct.SelectedIndex = -1;
        }

        private void LoadDepartments()
        {
            cboDepartment.DataSource = DepartmentRepository.GetAll(true);
        }

        private void LoadReceivers()
        {
            List<Person> people = PersonRepository.GetAll(true);
            people.Insert(0, new Person { Id = 0, Name = "（不填写）" });
            cboReceiver.DataSource = people;
            cboReceiver.DisplayMember = "Name";
            cboReceiver.ValueMember = "Id";
            cboReceiver.SelectedIndex = 0;
        }

        private int SelectedReceiverId()
        {
            return cboReceiver.SelectedValue == null ? 0 : Convert.ToInt32(cboReceiver.SelectedValue);
        }

        private string SelectedReceiverName()
        {
            int id = SelectedReceiverId();
            return id > 0 ? PersonRepository.GetName(id) : "";
        }

        private void LoadHistory()
        {
            dgvHistory.DataSource = IssueOutService.Search("", "", "");
        }

        private int SelectedProductId()
        {
            return cboProduct.SelectedValue == null ? 0 : Convert.ToInt32(cboProduct.SelectedValue);
        }

        private void UpdateBalance()
        {
            int id = SelectedProductId();
            if (id == 0) { lblBalance.Text = "当前库存：--"; return; }
            DataRowView row = cboProduct.SelectedItem as DataRowView;
            double stock = row == null ? StockRepository.GetBalance(id) : Convert.ToDouble(row["Stock"]);
            lblBalance.Text = "当前库存：" + stock.ToString("0.##");
        }

        private void OnAddItem()
        {
            int id = SelectedProductId();
            if (id == 0) { UiHelper.ShowError("请选择商品。"); return; }
            if (!ValidationHelper.IsPositiveNumber(txtQuantity.Text))
            { UiHelper.ShowError("数量必须是大于 0 的数字。"); return; }
            double qty = Convert.ToDouble(txtQuantity.Text);
            double stock = StockRepository.GetBalance(id);
            if (qty > stock) { UiHelper.ShowError("库存不足，当前库存 " + stock.ToString("0.##") + "。"); return; }

            foreach (DataRow row in _itemTable.Rows)
            {
                if (Convert.ToInt32(row["产品ID"]) == id)
                {
                    double newQty = Convert.ToDouble(row["数量"]) + qty;
                    if (newQty > stock) { UiHelper.ShowError("合计数量超过当前库存。"); return; }
                    row["数量"] = newQty;
                    txtQuantity.Text = "";
                    return;
                }
            }
            DataRowView product = cboProduct.SelectedItem as DataRowView;
            _itemTable.Rows.Add(id,
                product == null ? "" : product["Code"].ToString(),
                product == null ? "" : product["Name"].ToString(),
                product == null ? "" : (product["Spec"] == DBNull.Value ? "" : product["Spec"].ToString()),
                product == null ? "" : (product["Unit"] == DBNull.Value ? "" : product["Unit"].ToString()),
                qty, stock);
            txtQuantity.Text = "";
        }

        private void OnSubmit()
        {
            if (cboDepartment.SelectedValue == null) { UiHelper.ShowError("请选择领用部门。"); return; }
            if (_itemTable.Rows.Count == 0) { UiHelper.ShowError("请至少添加一条领用明细。"); return; }
            int deptId = Convert.ToInt32(cboDepartment.SelectedValue);
            List<IssueOutItem> items = new List<IssueOutItem>();
            foreach (DataRow row in _itemTable.Rows)
            {
                items.Add(new IssueOutItem
                {
                    ProductId = Convert.ToInt32(row["产品ID"]),
                    Quantity = Convert.ToDouble(row["数量"])
                });
            }
            try
            {
                int receiverId = SelectedReceiverId();
                string receiverName = SelectedReceiverName();
                IssueOutService.Create(deptId, items, receiverId, receiverName, txtRemark.Text);
                UiHelper.ShowInfo("领用单保存成功，库存已扣减。");
                _itemTable.Rows.Clear();
                txtRemark.Text = "";
                LoadProducts();
                UpdateBalance();
                LoadHistory();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnPrint()
        {
            IssueOutPrintData data = _itemTable.Rows.Count > 0
                ? CurrentPrintData() : SelectedHistoryPrintData();
            if (data == null)
            {
                UiHelper.ShowError("请先添加领用明细，或在下方选择一条历史领用单。");
                return;
            }

            IssueOutPrintDocument document = new IssueOutPrintDocument(data);
            using (PrintPreviewDialog preview = new PrintPreviewDialog())
            {
                preview.Document = document;
                preview.Text = "领用明细打印预览";
                preview.WindowState = FormWindowState.Maximized;
                preview.ShowDialog(this);
            }
        }

        private IssueOutPrintData CurrentPrintData()
        {
            IssueOutPrintData data = new IssueOutPrintData
            {
                DepartmentName = cboDepartment.Text,
                Receiver = SelectedReceiverName(),
                Operator = AuthService.CurrentUserName,
                CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                Remark = txtRemark.Text
            };
            foreach (DataRow row in _itemTable.Rows)
            {
                data.Items.Add(new IssueOutPrintRow
                {
                    Code = row["商品编码"].ToString(),
                    ProductName = row["商品名称"].ToString(),
                    Spec = row["规格"].ToString(),
                    Unit = row["单位"].ToString(),
                    Quantity = Convert.ToDouble(row["数量"])
                });
            }
            return data;
        }

        private IssueOutPrintData SelectedHistoryPrintData()
        {
            if (dgvHistory.CurrentRow == null || dgvHistory.CurrentRow.Index < 0) return null;
            DataTable history = dgvHistory.DataSource as DataTable;
            if (history == null || dgvHistory.CurrentRow.Index >= history.Rows.Count) return null;

            int id = Convert.ToInt32(history.Rows[dgvHistory.CurrentRow.Index]["序号"]);
            IssueOut doc = IssueOutService.Get(id);
            if (doc == null) return null;
            IssueOutPrintData data = new IssueOutPrintData
            {
                OutNo = doc.OutNo,
                DepartmentName = doc.DepartmentName,
                Receiver = doc.Receiver,
                Operator = doc.Operator,
                CreatedAt = doc.CreatedAt,
                Remark = doc.Remark
            };
            foreach (IssueOutItem item in doc.Items)
            {
                data.Items.Add(new IssueOutPrintRow
                {
                    Code = item.Code,
                    ProductName = item.ProductName,
                    Spec = item.Spec,
                    Unit = item.Unit,
                    Quantity = item.Quantity
                });
            }
            return data;
        }

        private void OnViewDetail()
        {
            if (dgvHistory.CurrentRow == null) { UiHelper.ShowError("请选择领用单。"); return; }
            int id = Convert.ToInt32(((DataTable)dgvHistory.DataSource).Rows[dgvHistory.CurrentRow.Index]["序号"]);
            IssueOut doc = IssueOutService.Get(id);
            if (doc == null) return;
            string receiver = string.IsNullOrEmpty(doc.Receiver) ? "未记录" : doc.Receiver;
            string detail = "领用单号：" + doc.OutNo + "\r\n部门：" + doc.DepartmentName +
                "\r\n领用人：" + receiver + "\r\n操作人：" + doc.Operator +
                "\r\n时间：" + doc.CreatedAt + "\r\n备注：" + doc.Remark + "\r\n\r\n明细：\r\n";
            foreach (IssueOutItem item in doc.Items)
                detail += "· " + item.ProductName + " × " + item.Quantity.ToString("0.##") + " " + item.Unit + "\r\n";
            UiHelper.ShowInfo(detail);
        }
    }
}
