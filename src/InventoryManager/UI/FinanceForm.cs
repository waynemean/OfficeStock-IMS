using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class FinanceForm : Form
    {
        private TabControl tabs;
        private DataGridView dgvPayable, dgvSupplierRec;
        private ComboBox cboSupplier;
        private DateTimePicker dtFrom, dtTo;
        private Label lblPayableSum;

        public FinanceForm()
        {
            Text = "应付账款";
            BackColor = UiHelper.Background;
            ClientSize = new Size(1000, 620);
            BuildUi();
            RefreshAll();
        }

        private void BuildUi()
        {
            tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.Controls.Add(Tab("应付账款", BuildPayable));
            tabs.Controls.Add(Tab("供应商对账", BuildSupplierReconcile));
            Controls.Add(tabs);
        }

        private TabPage Tab(string title, Action<Panel> builder)
        {
            TabPage page = new TabPage(title);
            page.BackColor = UiHelper.Surface;
            Panel body = new Panel { Dock = DockStyle.Fill, BackColor = UiHelper.Background };
            builder(body);
            page.Controls.Add(body);
            return page;
        }

        private void BuildPayable(Panel body)
        {
            Panel bar = Bar();
            lblPayableSum = new Label { Text = "应付合计：0", Location = new Point(400, 17), Size = new Size(220, 26), ForeColor = UiHelper.Danger, Font = new Font("微软雅黑", 10, FontStyle.Bold) };
            bar.Controls.Add(lblPayableSum);
            bar.Controls.Add(B("刷新", 640, delegate { RefreshPayable(); }, false));
            bar.Controls.Add(B("导出 Excel", 740, delegate { Export(dgvPayable, "应付账款"); }, false));
            bar.Controls.Add(B("付款登记", 850, delegate { OnPayable(); }, true));
            dgvPayable = Grid();
            body.Controls.Add(dgvPayable); body.Controls.Add(bar);
        }

        private void BuildSupplierReconcile(Panel body)
        {
            Panel bar = Bar();
            bar.Controls.Add(new Label { Text = "供应商", Location = new Point(400, 17), Size = new Size(56, 26), ForeColor = UiHelper.TextMain });
            cboSupplier = new ComboBox { Location = new Point(460, 13), Size = new Size(160, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id", DataSource = FinanceService.GetSupplierLookup() };
            bar.Controls.Add(cboSupplier);
            bar.Controls.Add(B("查询", 640, delegate { RefreshSupplierRec(); }, false));
            bar.Controls.Add(B("导出 Excel", 740, delegate { Export(dgvSupplierRec, "供应商对账"); }, false));
            dgvSupplierRec = Grid();
            body.Controls.Add(dgvSupplierRec); body.Controls.Add(bar);
        }

        private Panel Bar()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiHelper.Surface };
            bar.Tag = "card";
            bar.Controls.Add(new Label { Text = "开始", Location = new Point(14, 17), Size = new Size(40, 26), ForeColor = UiHelper.TextMain });
            dtFrom = new DateTimePicker { Location = new Point(56, 13), Size = new Size(130, 28), Format = DateTimePickerFormat.Short };
            dtFrom.MinDate = new DateTime(2000, 1, 1);
            dtFrom.MaxDate = new DateTime(2099, 12, 31);
            dtFrom.Value = DateTime.Now.AddMonths(-1);
            bar.Controls.Add(dtFrom);
            bar.Controls.Add(new Label { Text = "结束", Location = new Point(196, 17), Size = new Size(40, 26), ForeColor = UiHelper.TextMain });
            dtTo = new DateTimePicker { Location = new Point(238, 13), Size = new Size(130, 28), Format = DateTimePickerFormat.Short };
            dtTo.MinDate = new DateTime(2000, 1, 1);
            dtTo.MaxDate = new DateTime(2099, 12, 31);
            dtTo.Value = DateTime.Now;
            bar.Controls.Add(dtTo);
            return bar;
        }

        private DataGridView Grid()
        {
            DataGridView g = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(g);
            return g;
        }

        private Button B(string text, int x, EventHandler click, bool primary)
        {
            Button b = new Button { Text = text, Location = new Point(x, 12), Size = new Size(94, 32) };
            UiHelper.StyleButton(b, primary);
            b.Click += click;
            return b;
        }

        public void SelectTab(int index)
        {
            if (tabs != null && index >= 0 && index < tabs.TabCount) tabs.SelectedIndex = index;
        }

        private void RefreshAll()
        {
            RefreshPayable(); RefreshSupplierRec();
        }

        private void RefreshPayable()
        {
            DataTable table = FinanceService.GetPayables();
            dgvPayable.DataSource = table;
            double sum = 0;
            foreach (DataRow row in table.Rows) sum += Convert.ToDouble(row["应付余额"]);
            lblPayableSum.Text = "应付合计：" + sum.ToString("0.##");
        }

        private void RefreshSupplierRec()
        {
            int id = cboSupplier.SelectedValue == null ? 0 : Convert.ToInt32(cboSupplier.SelectedValue);
            dgvSupplierRec.DataSource = FinanceService.SupplierReconcile(id, DateFrom(), DateTo());
        }

        private string DateFrom() { return dtFrom.Value.ToString("yyyy-MM-dd"); }
        private string DateTo() { return dtTo.Value.ToString("yyyy-MM-dd"); }

        private void OnPayable()
        {
            if (dgvPayable.CurrentRow == null) { UiHelper.ShowError("请选择供应商。"); return; }
            int id = Convert.ToInt32(((DataTable)dgvPayable.DataSource).Rows[dgvPayable.CurrentRow.Index]["供应商Id"]);
            AmountDialog dialog = new AmountDialog("付款登记", FinanceService.GetAccounts());
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { FinanceService.RecordPayable(dialog.Amount, id, dialog.AccountId, dialog.Remark); RefreshPayable(); RefreshSupplierRec(); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void Export(DataGridView grid, string title)
        {
            if (grid.DataSource == null) { UiHelper.ShowError("没有可导出的数据。"); return; }
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = title + "_" + DateTime.Now.ToString("yyyyMMdd") + ".xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.Export((DataTable)grid.DataSource, dialog.FileName, title); UiHelper.ShowInfo("导出成功。"); }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }
    }

    internal class AmountDialog : Form
    {
        private TextBox txtAmount, txtRemark;
        private ComboBox cboAccount;
        public double Amount { get { double v; double.TryParse(txtAmount.Text, out v); return v; } }
        public int? AccountId { get { return cboAccount.SelectedValue == null ? (int?)null : Convert.ToInt32(cboAccount.SelectedValue); } }
        public string Remark { get { return txtRemark.Text.Trim(); } }

        public AmountDialog(string title, System.Collections.Generic.List<Account> accounts)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 210);
            BackColor = UiHelper.Background;
            Controls.Add(new Label { Text = "金额", Location = new Point(24, 20), Size = new Size(60, 26), ForeColor = UiHelper.TextMain });
            txtAmount = new TextBox { Location = new Point(90, 16), Size = new Size(290, 28) };
            Controls.Add(txtAmount);
            Controls.Add(new Label { Text = "账户", Location = new Point(24, 60), Size = new Size(60, 26), ForeColor = UiHelper.TextMain });
            cboAccount = new ComboBox { Location = new Point(90, 56), Size = new Size(290, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id", DataSource = accounts };
            Controls.Add(cboAccount);
            Controls.Add(new Label { Text = "备注", Location = new Point(24, 100), Size = new Size(60, 26), ForeColor = UiHelper.TextMain });
            txtRemark = new TextBox { Location = new Point(90, 96), Size = new Size(290, 28) };
            Controls.Add(txtRemark);
            Button ok = new Button { Text = "确定", Location = new Point(140, 150), Size = new Size(110, 32) };
            Button cancel = new Button { Text = "取消", Location = new Point(260, 150), Size = new Size(110, 32) };
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate { if (Amount <= 0) { UiHelper.ShowError("金额必须大于 0。"); return; } DialogResult = DialogResult.OK; Close(); };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(ok); Controls.Add(cancel);
        }
    }
}
