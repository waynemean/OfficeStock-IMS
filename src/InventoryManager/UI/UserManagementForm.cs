using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class UserManagementForm : Form
    {
        private DataGridView dgv;
        private Button btnAdd;
        private Button btnToggle;
        private Button btnRole;
        private Button btnReset;

        public UserManagementForm()
        {
            Text = "用户管理";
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

            btnAdd = NewButton("新增用户", 0);
            btnToggle = NewButton("启用 / 停用", 1);
            btnRole = NewButton("设置角色", 2);
            btnReset = NewButton("重置密码", 3);
            btnAdd.Click += delegate(object s, EventArgs e) { OnAdd(); };
            btnToggle.Click += delegate(object s, EventArgs e) { OnToggle(); };
            btnRole.Click += delegate(object s, EventArgs e) { OnRole(); };
            btnReset.Click += delegate(object s, EventArgs e) { OnReset(); };
            bar.Controls.Add(btnAdd); bar.Controls.Add(btnToggle); bar.Controls.Add(btnRole); bar.Controls.Add(btnReset);

            dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            dgv.Margin = new Padding(12);
            UiHelper.StyleGrid(dgv);
            dgv.DoubleClick += delegate(object s, EventArgs e) { OnToggle(); };

            Controls.Add(dgv);
            Controls.Add(bar);
        }

        private Button NewButton(string text, int index)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(12 + index * 120, 10);
            button.Size = new Size(110, 34);
            UiHelper.StyleButton(button, index == 0);
            return button;
        }

        private void LoadData()
        {
            dgv.DataSource = UserRepository.GetAll();
        }

        private int SelectedId()
        {
            if (dgv.CurrentRow == null) return 0;
            return Convert.ToInt32(dgv.CurrentRow.Cells["序号"].Value);
        }

        private string SelectedName()
        {
            if (dgv.CurrentRow == null) return "";
            return Convert.ToString(dgv.CurrentRow.Cells["账号"].Value);
        }

        private void OnAdd()
        {
            AddUserDialog dialog = new AddUserDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (UserRepository.UserNameExists(dialog.UserName, 0))
                {
                    UiHelper.ShowError("账号已存在。");
                    return;
                }
                UserRepository.Insert(dialog.UserName, dialog.Role, dialog.Password);
                OperationLogRepository.Add(AuthService.CurrentUserName, "新增用户", dialog.UserName + " / " + dialog.Role);
                LoadData();
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnToggle()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择用户。"); return; }
            if (id == AuthService.CurrentUser.Id) { UiHelper.ShowError("不能停用当前登录账号。"); return; }
            DataRow row = ((DataTable)dgv.DataSource).Select("[序号]=" + id.ToString())[0];
            bool enabled = Convert.ToInt32(row["启用"]) == 1;
            if (!UiHelper.Confirm("确定要" + (enabled ? "停用" : "启用") + "用户 " + SelectedName() + " 吗？")) return;
            UserRepository.SetEnabled(id, !enabled);
            OperationLogRepository.Add(AuthService.CurrentUserName, enabled ? "停用用户" : "启用用户", SelectedName());
            LoadData();
        }

        private void OnRole()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择用户。"); return; }
            string current = Convert.ToString(dgv.CurrentRow.Cells["角色"].Value);
            string role = current == "管理员" ? "操作员" : "管理员";
            if (!UiHelper.Confirm("将 " + SelectedName() + " 设置为 " + role + "？")) return;
            UserRepository.SetRole(id, role);
            OperationLogRepository.Add(AuthService.CurrentUserName, "设置角色", SelectedName() + " -> " + role);
            LoadData();
        }

        private void OnReset()
        {
            int id = SelectedId();
            if (id == 0) { UiHelper.ShowError("请选择用户。"); return; }
            if (!UiHelper.Confirm("确定重置用户 " + SelectedName() + " 的密码为 admin123 吗？")) return;
            UserRepository.ResetPassword(id, "admin123");
            OperationLogRepository.Add(AuthService.CurrentUserName, "重置密码", SelectedName());
            LoadData();
        }
    }

    internal class AddUserDialog : Form
    {
        private TextBox txtName;
        private ComboBox cmbRole;
        private TextBox txtPassword;

        public string UserName { get { return txtName.Text.Trim(); } }
        public string Role { get { return Convert.ToString(cmbRole.SelectedItem); } }
        public string Password { get { return txtPassword.Text; } }

        public AddUserDialog()
        {
            Text = "新增用户";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(340, 210);
            BackColor = Color.White;

            Label l1 = new Label(); l1.Text = "账号"; l1.Location = new Point(24, 22); l1.Size = new Size(70, 26);
            txtName = new TextBox(); txtName.Location = new Point(100, 18); txtName.Size = new Size(210, 28);
            Label l2 = new Label(); l2.Text = "角色"; l2.Location = new Point(24, 62); l2.Size = new Size(70, 26);
            cmbRole = new ComboBox(); cmbRole.Location = new Point(100, 58); cmbRole.Size = new Size(210, 28);
            cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRole.Items.Add("操作员"); cmbRole.Items.Add("管理员"); cmbRole.SelectedIndex = 0;
            Label l3 = new Label(); l3.Text = "初始密码"; l3.Location = new Point(24, 102); l3.Size = new Size(70, 26);
            txtPassword = new TextBox(); txtPassword.Location = new Point(100, 98); txtPassword.Size = new Size(210, 28);
            txtPassword.Text = "admin123";

            Button ok = new Button(); ok.Text = "确定"; ok.Location = new Point(100, 150); ok.Size = new Size(100, 32);
            Button cancel = new Button(); cancel.Text = "取消"; cancel.Location = new Point(210, 150); cancel.Size = new Size(100, 32);
            UiHelper.StyleButton(ok, true); UiHelper.StyleButton(cancel, false);
            ok.Click += delegate(object s, EventArgs e) { OnOk(); };
            cancel.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(l1); Controls.Add(txtName); Controls.Add(l2); Controls.Add(cmbRole);
            Controls.Add(l3); Controls.Add(txtPassword); Controls.Add(ok); Controls.Add(cancel);
        }

        private void OnOk()
        {
            if (ValidationHelper.IsEmpty(UserName)) { UiHelper.ShowError("请输入账号。"); return; }
            if (Password.Length < 6) { UiHelper.ShowError("密码至少 6 位。"); return; }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
