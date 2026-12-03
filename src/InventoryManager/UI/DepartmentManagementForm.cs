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
    /// <summary>科室档案管理：新增、编辑、停用启用、删除校验。</summary>
    public partial class DepartmentManagementForm : Form
    {
        private TextBox txtKeyword;
        private DataGridView dgv;

        public DepartmentManagementForm()
        {
            Text = "科室档案";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            BuildUi();
            DepartmentRepository.EnsureSeed();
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
            dgv.DataSource = DepartmentRepository.Search(txtKeyword.Text.Trim());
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
            Department dept = new Department { Enabled = true };
            if (isEdit)
            {
                if (id == 0) { UiHelper.ShowError("请选择科室。"); return; }
                dept = DepartmentRepository.Get(id);
                if (dept == null) { UiHelper.ShowError("科室不存在。"); return; }
            }
            DepartmentDialog dialog = new DepartmentDialog(dept, isEdit);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                dept.Code = dialog.Code;
                dept.Name = dialog.NameValue;
                dept.Contact = dialog.Contact;
                dept.Phone = dialog.Phone;
                dept.Remark = dialog.Remark;
                if (isEdit) DepartmentRepository.Update(dept);
                else DepartmentRepository.Insert(dept);
                OperationLogRepository.Add(AuthService.CurrentUserName, "科室档案",
                    (isEdit ? "编辑" : "新增") + "科室 " + dept.Name);
                LoadData();
                UiHelper.ShowInfo(isEdit ? "更新成功。" : "新增成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnToggle()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择科室。"); return; }
            Department dept = DepartmentRepository.Get(id);
            if (dept == null) return;
            if (!UiHelper.Confirm("确定要" + (dept.Enabled ? "停用" : "启用") + "科室「" + dept.Name + "」？")) return;
            try { DepartmentRepository.SetEnabled(id, !dept.Enabled); LoadData(); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnDelete()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择科室。"); return; }
            Department dept = DepartmentRepository.Get(id);
            if (dept == null) return;
            if (DepartmentRepository.IsReferenced(id))
            {
                UiHelper.ShowError("科室「" + dept.Name + "」已有领用记录，不能删除。\r\n如需停用请使用「停用/启用」。");
                return;
            }
            if (!UiHelper.Confirm("确定删除科室「" + dept.Name + "」？此操作不可恢复。")) return;
            try
            {
                DepartmentRepository.Delete(id);
                OperationLogRepository.Add(AuthService.CurrentUserName, "科室档案", "删除科室 " + dept.Name);
                LoadData();
                UiHelper.ShowInfo("删除成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }
    }

    internal class DepartmentDialog : Form
    {
        private TextBox txtCode, txtName, txtContact, txtPhone, txtRemark;
        public string Code { get { return txtCode.Text.Trim(); } }
        public string NameValue { get { return txtName.Text.Trim(); } }
        public string Contact { get { return txtContact.Text.Trim(); } }
        public string Phone { get { return txtPhone.Text.Trim(); } }
        public string Remark { get { return txtRemark.Text.Trim(); } }

        public DepartmentDialog(Department dept, bool isEdit)
        {
            Text = isEdit ? "编辑科室" : "新增科室";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 360);
            BackColor = UiHelper.Surface;
            string[] labels = { "科室编码 *", "科室名称 *", "联系人", "电话", "备注" };
            TextBox[] inputs = new TextBox[5];
            for (int i = 0; i < labels.Length; i++)
            {
                Controls.Add(new Label { Text = labels[i], Location = new Point(24, 20 + i * 52), Size = new Size(100, 26), ForeColor = UiHelper.TextMain });
                inputs[i] = new TextBox { Location = new Point(130, 16 + i * 52), Size = new Size(280, 28) };
                Controls.Add(inputs[i]);
            }
            txtCode = inputs[0]; txtName = inputs[1]; txtContact = inputs[2]; txtPhone = inputs[3]; txtRemark = inputs[4];
            txtCode.Text = dept.Code; txtName.Text = dept.Name; txtContact.Text = dept.Contact;
            txtPhone.Text = dept.Phone; txtRemark.Text = dept.Remark;

            Button ok = new Button { Text = "确定", Location = new Point(220, 306), Size = new Size(100, 32) };
            Button cancel = new Button { Text = "取消", Location = new Point(334, 306), Size = new Size(100, 32) };
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate
            {
                if (Code.Length == 0) { UiHelper.ShowError("请输入科室编码。"); return; }
                if (NameValue.Length == 0) { UiHelper.ShowError("请输入科室名称。"); return; }
                if (DepartmentRepository.CodeExists(Code, dept.Id))
                { UiHelper.ShowError("科室编码已存在。"); return; }
                DialogResult = DialogResult.OK; Close();
            };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(ok); Controls.Add(cancel);
        }
    }
}
