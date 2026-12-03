using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>供应商档案管理：新增、编辑、停用启用、删除校验、Excel 导入导出。</summary>
    public partial class SupplierManagementForm : Form
    {
        private static readonly string[] ImportColumns = { "名称", "联系人", "电话", "地址" };
        private static readonly string[] ImportSample = { "某某办公用品公司", "王五", "13700000000", "示例地址" };

        private TextBox txtKeyword;
        private DataGridView dgv;

        public SupplierManagementForm()
        {
            Text = "供应商档案";
            BackColor = UiHelper.Background;
            ClientSize = new Size(1080, 560);
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiHelper.Surface };
            bar.Tag = "card";
            bar.Controls.Add(new Label { Text = "关键字", Location = new Point(14, 17), Size = new Size(56, 26), ForeColor = UiHelper.TextMain });
            txtKeyword = new TextBox { Location = new Point(70, 13), Size = new Size(200, 28) };
            txtKeyword.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { LoadData(); e.Handled = true; } };
            bar.Controls.Add(txtKeyword);
            bar.Controls.Add(B("查询", 286, delegate { LoadData(); }, false));
            bar.Controls.Add(B("新增", 390, delegate { OnEdit(false); }, true));
            bar.Controls.Add(B("编辑", 490, delegate { OnEdit(true); }, false));
            bar.Controls.Add(B("停用/启用", 590, delegate { OnToggle(); }, false));
            bar.Controls.Add(B("删除", 700, delegate { OnDelete(); }, false));
            bar.Controls.Add(B("导入 Excel", 800, delegate { OnImport(); }, false));
            bar.Controls.Add(B("导出 Excel", 900, delegate { OnExport(); }, false));
            bar.Controls.Add(B("下载模板", 980, delegate { OnTemplate(); }, false));

            dgv = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgv);
            dgv.DoubleClick += delegate { OnEdit(true); };

            Controls.Add(dgv);
            Controls.Add(bar);
        }

        private Button B(string text, int x, EventHandler click, bool primary)
        {
            Button b = new Button { Text = text, Location = new Point(x, 12), Size = new Size(94, 32) };
            UiHelper.StyleButton(b, primary);
            b.Click += click;
            return b;
        }

        private void LoadData()
        {
            dgv.DataSource = SupplierRepository.Search(txtKeyword.Text.Trim());
        }

        private int SelectedId()
        {
            if (dgv.CurrentRow == null || dgv.DataSource == null) return 0;
            DataTable table = (DataTable)dgv.DataSource;
            int index = dgv.CurrentRow.Index;
            return index < table.Rows.Count ? Convert.ToInt32(table.Rows[index]["序号"]) : 0;
        }

        private void OnEdit(bool isEdit)
        {
            int id = SelectedId();
            Supplier supplier = new Supplier { Enabled = true };
            if (isEdit)
            {
                if (id == 0) { UiHelper.ShowError("请选择供应商。"); return; }
                supplier = SupplierRepository.Get(id);
                if (supplier == null) { UiHelper.ShowError("供应商不存在。"); return; }
            }
            SupplierDialog dialog = new SupplierDialog(supplier, isEdit);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                supplier.Name = dialog.NameValue;
                supplier.Contact = dialog.Contact;
                supplier.Phone = dialog.Phone;
                supplier.Address = dialog.Address;
                if (isEdit) SupplierRepository.Update(supplier);
                else SupplierRepository.Insert(supplier);
                OperationLogRepository.Add(AuthService.CurrentUserName, "供应商档案",
                    (isEdit ? "编辑" : "新增") + "供应商 " + supplier.Name);
                LoadData();
                UiHelper.ShowInfo(isEdit ? "更新成功。" : "新增成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnToggle()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择供应商。"); return; }
            Supplier supplier = SupplierRepository.Get(id);
            if (supplier == null) return;
            if (!UiHelper.Confirm("确定要" + (supplier.Enabled ? "停用" : "启用") + "供应商「" + supplier.Name + "」？")) return;
            try { SupplierRepository.SetEnabled(id, !supplier.Enabled); LoadData(); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnDelete()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择供应商。"); return; }
            Supplier supplier = SupplierRepository.Get(id);
            if (supplier == null) return;
            if (SupplierRepository.IsReferenced(id))
            {
                UiHelper.ShowError("供应商「" + supplier.Name + "」已被入库流水或退货单引用，不能删除。\r\n如需停用请使用「停用/启用」。");
                return;
            }
            if (!UiHelper.Confirm("确定删除供应商「" + supplier.Name + "」？此操作不可恢复。")) return;
            try
            {
                SupplierRepository.Delete(id);
                OperationLogRepository.Add(AuthService.CurrentUserName, "供应商档案", "删除供应商 " + supplier.Name);
                LoadData();
                UiHelper.ShowInfo("删除成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnImport()
        {
            OpenFileDialog dialog = new OpenFileDialog { Filter = "Excel 文件|*.xlsx;*.xls", Title = "选择供应商档案 Excel" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                DataTable table = ExcelImportExportService.Import(dialog.FileName, ImportColumns);
                int added = 0, skipped = 0;
                foreach (DataRow row in table.Rows)
                {
                    string name = row["名称"].ToString().Trim();
                    if (name.Length == 0) { skipped++; continue; }
                    if (SupplierRepository.NameExists(name, 0)) { skipped++; continue; }
                    SupplierRepository.Insert(new Supplier
                    {
                        Name = name, Enabled = true,
                        Contact = row["联系人"].ToString().Trim(),
                        Phone = row["电话"].ToString().Trim(),
                        Address = row["地址"].ToString().Trim()
                    });
                    added++;
                }
                OperationLogRepository.Add(AuthService.CurrentUserName, "供应商档案", "导入供应商 " + added + " 条，跳过 " + skipped + " 条");
                LoadData();
                UiHelper.ShowInfo("导入完成：新增 " + added + " 条，跳过 " + skipped + " 条（名称重复或名称为空）。");
            }
            catch (Exception ex) { UiHelper.ShowError("导入失败：" + ex.Message); }
        }

        private void OnExport()
        {
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "供应商档案_" + DateTime.Now.ToString("yyyyMMdd") + ".xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.Export((DataTable)dgv.DataSource, dialog.FileName, "供应商档案"); UiHelper.ShowInfo("导出成功。"); }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }

        private void OnTemplate()
        {
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "供应商档案-导入模板.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.DownloadTemplate(dialog.FileName, "供应商档案", ImportColumns, ImportSample); UiHelper.ShowInfo("模板已下载。"); }
            catch (Exception ex) { UiHelper.ShowError("生成模板失败：" + ex.Message); }
        }
    }

    internal class SupplierDialog : Form
    {
        private TextBox txtName, txtContact, txtPhone, txtAddress;
        public string NameValue { get { return txtName.Text.Trim(); } }
        public string Contact { get { return txtContact.Text.Trim(); } }
        public string Phone { get { return txtPhone.Text.Trim(); } }
        public string Address { get { return txtAddress.Text.Trim(); } }

        public SupplierDialog(Supplier supplier, bool isEdit)
        {
            Text = isEdit ? "编辑供应商" : "新增供应商";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 300);
            BackColor = UiHelper.Surface;
            string[] labels = { "供应商名称 *", "联系人", "电话", "地址" };
            TextBox[] inputs = new TextBox[4];
            for (int i = 0; i < labels.Length; i++)
            {
                Controls.Add(new Label { Text = labels[i], Location = new Point(24, 24 + i * 52), Size = new Size(100, 26), ForeColor = UiHelper.TextMain });
                inputs[i] = new TextBox { Location = new Point(130, 20 + i * 52), Size = new Size(280, 28) };
                Controls.Add(inputs[i]);
            }
            txtName = inputs[0]; txtContact = inputs[1]; txtPhone = inputs[2]; txtAddress = inputs[3];
            txtName.Text = supplier.Name; txtContact.Text = supplier.Contact;
            txtPhone.Text = supplier.Phone; txtAddress.Text = supplier.Address;

            Button ok = new Button { Text = "确定", Location = new Point(220, 246), Size = new Size(100, 32) };
            Button cancel = new Button { Text = "取消", Location = new Point(334, 246), Size = new Size(100, 32) };
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate
            {
                if (NameValue.Length == 0) { UiHelper.ShowError("请输入供应商名称。"); return; }
                if (SupplierRepository.NameExists(NameValue, supplier.Id))
                { UiHelper.ShowError("供应商名称已存在。"); return; }
                DialogResult = DialogResult.OK; Close();
            };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(ok); Controls.Add(cancel);
        }
    }
}
