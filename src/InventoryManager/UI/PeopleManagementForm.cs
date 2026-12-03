using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>人员档案：新增、编辑、停用启用、删除校验、Excel 导入导出。</summary>
    public partial class PeopleManagementForm : Form
    {
        private static readonly string[] ImportColumns = { "工号", "姓名", "所属部门", "电话", "备注" };
        private static readonly string[] ImportSample = { "P001", "张三", "行政部", "13800000000", "示例" };

        private TextBox txtKeyword;
        private DataGridView dgv;

        public PeopleManagementForm()
        {
            Text = "人员档案";
            BackColor = UiHelper.Background;
            ClientSize = new Size(980, 560);
            BuildUi();
            DepartmentRepository.EnsureSeed();
            LoadData();
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiHelper.Surface };
            bar.Tag = "card";
            bar.Controls.Add(new Label { Text = "关键字", Location = new Point(14, 17), Size = new Size(56, 26), ForeColor = UiHelper.TextMain });
            txtKeyword = new TextBox { Location = new Point(70, 13), Size = new Size(180, 28) };
            txtKeyword.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { LoadData(); e.Handled = true; } };
            bar.Controls.Add(txtKeyword);
            bar.Controls.Add(B("查询", 260, delegate { LoadData(); }, false));
            bar.Controls.Add(B("新增", 360, delegate { OnEdit(false); }, true));
            bar.Controls.Add(B("编辑", 460, delegate { OnEdit(true); }, false));
            bar.Controls.Add(B("停用/启用", 560, delegate { OnToggle(); }, false));
            bar.Controls.Add(B("删除", 670, delegate { OnDelete(); }, false));
            bar.Controls.Add(B("导入 Excel", 770, delegate { OnImport(); }, false));
            bar.Controls.Add(B("导出 Excel", 880, delegate { OnExport(); }, false));

            Panel tip = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = UiHelper.Surface };
            Label link = new Label { Text = "首次导入请先下载模板：导入菜单中的「下载模板」", Location = new Point(14, 8), Size = new Size(500, 24), ForeColor = UiHelper.Secondary };
            tip.Controls.Add(link);
            Button btnTemplate = new Button { Text = "下载模板", Location = new Point(860, 2), Size = new Size(100, 28) };
            UiHelper.StyleButton(btnTemplate, false);
            btnTemplate.Click += delegate { OnTemplate(); };
            tip.Controls.Add(btnTemplate);

            dgv = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgv);
            dgv.DoubleClick += delegate { OnEdit(true); };

            Controls.Add(dgv);
            Controls.Add(bar);
            Controls.Add(tip);
        }

        private Button B(string text, int x, EventHandler click, bool primary)
        {
            Button b = new Button { Text = text, Location = new Point(x, 12), Size = new Size(94, 32) };
            UiHelper.StyleButton(b, primary);
            b.Click += click;
            return b;
        }

        private void LoadData() { dgv.DataSource = PersonRepository.Search(txtKeyword.Text.Trim()); }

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
            Person person = new Person { Enabled = true };
            if (isEdit)
            {
                if (id == 0) { UiHelper.ShowError("请选择人员。"); return; }
                person = PersonRepository.Get(id);
                if (person == null) { UiHelper.ShowError("人员不存在。"); return; }
            }
            PersonDialog dialog = new PersonDialog(person, isEdit);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                person.Code = dialog.Code;
                person.Name = dialog.NameValue;
                person.DepartmentId = dialog.DepartmentId;
                person.Phone = dialog.Phone;
                person.Remark = dialog.Remark;
                if (isEdit) PersonRepository.Update(person);
                else PersonRepository.Insert(person);
                OperationLogRepository.Add(AuthService.CurrentUserName, "人员档案",
                    (isEdit ? "编辑" : "新增") + "人员 " + person.Name);
                LoadData();
                UiHelper.ShowInfo(isEdit ? "更新成功。" : "新增成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnToggle()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择人员。"); return; }
            Person p = PersonRepository.Get(id);
            if (p == null) return;
            if (!UiHelper.Confirm("确定要" + (p.Enabled ? "停用" : "启用") + "人员「" + p.Name + "」？")) return;
            try { PersonRepository.SetEnabled(id, !p.Enabled); LoadData(); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnDelete()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择人员。"); return; }
            Person p = PersonRepository.Get(id);
            if (p == null) return;
            if (PersonRepository.IsReferenced(id))
            { UiHelper.ShowError("人员「" + p.Name + "」已被领用单引用，不能删除。\r\n如需停用请使用「停用/启用」。"); return; }
            if (!UiHelper.Confirm("确定删除人员「" + p.Name + "」？此操作不可恢复。")) return;
            try
            {
                PersonRepository.Delete(id);
                OperationLogRepository.Add(AuthService.CurrentUserName, "人员档案", "删除人员 " + p.Name);
                LoadData();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnImport()
        {
            OpenFileDialog dialog = new OpenFileDialog { Filter = "Excel 文件|*.xlsx;*.xls", Title = "选择人员档案 Excel" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                DataTable table = ExcelImportExportService.Import(dialog.FileName, ImportColumns);
                int added = 0, skipped = 0;
                Dictionary<string, int> deptMap = new Dictionary<string, int>();
                foreach (Department d in DepartmentRepository.GetAll()) deptMap[d.Name] = d.Id;
                foreach (DataRow row in table.Rows)
                {
                    string code = row["工号"].ToString().Trim();
                    string name = row["姓名"].ToString().Trim();
                    if (code.Length == 0 || name.Length == 0) { skipped++; continue; }
                    if (PersonRepository.CodeExists(code, 0)) { skipped++; continue; }
                    string deptName = row["所属部门"].ToString().Trim();
                    int deptId = deptName.Length > 0 && deptMap.ContainsKey(deptName) ? deptMap[deptName] : 0;
                    PersonRepository.Insert(new Person
                    {
                        Code = code, Name = name, DepartmentId = deptId,
                        Phone = row["电话"].ToString().Trim(), Remark = row["备注"].ToString().Trim(), Enabled = true
                    });
                    added++;
                }
                OperationLogRepository.Add(AuthService.CurrentUserName, "人员档案", "导入人员 " + added + " 条，跳过 " + skipped + " 条");
                LoadData();
                UiHelper.ShowInfo("导入完成：新增 " + added + " 条，跳过 " + skipped + " 条（工号重复或必填为空）。");
            }
            catch (Exception ex) { UiHelper.ShowError("导入失败：" + ex.Message); }
        }

        private void OnExport()
        {
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "人员档案_" + DateTime.Now.ToString("yyyyMMdd") + ".xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.Export((DataTable)dgv.DataSource, dialog.FileName, "人员档案"); UiHelper.ShowInfo("导出成功。"); }
            catch (Exception ex) { UiHelper.ShowError("导出失败：" + ex.Message); }
        }

        private void OnTemplate()
        {
            SaveFileDialog dialog = new SaveFileDialog { Filter = "Excel 文件|*.xlsx", FileName = "人员档案-导入模板.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { ExcelImportExportService.DownloadTemplate(dialog.FileName, "人员档案", ImportColumns, ImportSample); UiHelper.ShowInfo("模板已下载，请按表头填写后导入。"); }
            catch (Exception ex) { UiHelper.ShowError("生成模板失败：" + ex.Message); }
        }
    }

    internal class PersonDialog : Form
    {
        private TextBox txtCode, txtName, txtPhone, txtRemark;
        private ComboBox cboDepartment;
        public string Code { get { return txtCode.Text.Trim(); } }
        public string NameValue { get { return txtName.Text.Trim(); } }
        public int DepartmentId { get { return cboDepartment.SelectedValue == null ? 0 : Convert.ToInt32(cboDepartment.SelectedValue); } }
        public string Phone { get { return txtPhone.Text.Trim(); } }
        public string Remark { get { return txtRemark.Text.Trim(); } }

        public PersonDialog(Person person, bool isEdit)
        {
            Text = isEdit ? "编辑人员" : "新增人员";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 340);
            BackColor = UiHelper.Surface;
            string[] labels = { "工号 *", "姓名 *", "所属部门", "电话", "备注" };
            for (int i = 0; i < labels.Length; i++)
                Controls.Add(new Label { Text = labels[i], Location = new Point(24, 20 + i * 52), Size = new Size(90, 26), ForeColor = UiHelper.TextMain });

            txtCode = new TextBox { Location = new Point(120, 16), Size = new Size(300, 28), Text = person.Code };
            txtName = new TextBox { Location = new Point(120, 68), Size = new Size(300, 28), Text = person.Name };
            cboDepartment = new ComboBox { Location = new Point(120, 120), Size = new Size(300, 28), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id", DataSource = DepartmentRepository.GetAll(true) };
            cboDepartment.SelectedValue = person.DepartmentId;
            txtPhone = new TextBox { Location = new Point(120, 172), Size = new Size(300, 28), Text = person.Phone };
            txtRemark = new TextBox { Location = new Point(120, 224), Size = new Size(300, 28), Text = person.Remark };
            Controls.Add(txtCode); Controls.Add(txtName); Controls.Add(cboDepartment); Controls.Add(txtPhone); Controls.Add(txtRemark);

            Button ok = new Button { Text = "确定", Location = new Point(230, 286), Size = new Size(100, 32) };
            Button cancel = new Button { Text = "取消", Location = new Point(344, 286), Size = new Size(100, 32) };
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate
            {
                if (Code.Length == 0) { UiHelper.ShowError("请输入工号。"); return; }
                if (NameValue.Length == 0) { UiHelper.ShowError("请输入姓名。"); return; }
                if (PersonRepository.CodeExists(Code, person.Id)) { UiHelper.ShowError("工号已存在。"); return; }
                DialogResult = DialogResult.OK; Close();
            };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(ok); Controls.Add(cancel);
        }
    }
}
