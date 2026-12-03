using System;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
            this.Icon = UiHelper.AppIcon();
            UiHelper.StyleButton(btnLogin, true);
            UiHelper.StyleButton(btnCancel, false);
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (ValidationHelper.IsEmpty(txtUser.Text) || ValidationHelper.IsEmpty(txtPassword.Text))
            {
                UiHelper.ShowError("请输入账号和密码。");
                return;
            }
            try
            {
                UserAccount user = AuthService.Login(txtUser.Text.Trim(), txtPassword.Text);
                if (user == null)
                {
                    UiHelper.ShowError("账号或密码错误，或账号已停用。");
                    return;
                }
                if (user.MustChangePassword)
                {
                    ChangePasswordDialog dialog = new ChangePasswordDialog(false);
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        AuthService.Logout();
                        return;
                    }
                    AuthService.ChangePasswordAfterLogin(dialog.NewPassword);
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex);
                UiHelper.ShowError(ex.Message);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }

    internal class ChangePasswordDialog : Form
    {
        private TextBox txtOld;
        private TextBox txtNew;
        private TextBox txtConfirm;
        private bool requireOld;

        public string OldPassword { get { return txtOld.Text; } }
        public string NewPassword { get { return txtNew.Text; } }

        public ChangePasswordDialog(bool requireOldPassword)
        {
            requireOld = requireOldPassword;
            Text = "修改密码";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new System.Drawing.Size(360, 200);
            BackColor = System.Drawing.Color.White;

            Label l1 = new Label();
            l1.Text = "原密码";
            l1.Location = new System.Drawing.Point(24, 24);
            l1.Size = new System.Drawing.Size(70, 26);
            txtOld = new TextBox();
            txtOld.Location = new System.Drawing.Point(100, 20);
            txtOld.Size = new System.Drawing.Size(230, 28);
            txtOld.UseSystemPasswordChar = true;
            txtOld.Visible = requireOld;
            l1.Visible = requireOld;

            Label l2 = new Label();
            l2.Text = "新密码";
            l2.Location = new System.Drawing.Point(24, 64);
            l2.Size = new System.Drawing.Size(70, 26);
            txtNew = new TextBox();
            txtNew.Location = new System.Drawing.Point(100, 60);
            txtNew.Size = new System.Drawing.Size(230, 28);
            txtNew.UseSystemPasswordChar = true;

            Label l3 = new Label();
            l3.Text = "确认密码";
            l3.Location = new System.Drawing.Point(24, 102);
            l3.Size = new System.Drawing.Size(70, 26);
            txtConfirm = new TextBox();
            txtConfirm.Location = new System.Drawing.Point(100, 98);
            txtConfirm.Size = new System.Drawing.Size(230, 28);
            txtConfirm.UseSystemPasswordChar = true;

            Button ok = new Button();
            ok.Text = "确定";
            ok.Location = new System.Drawing.Point(100, 144);
            ok.Size = new System.Drawing.Size(110, 32);
            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Location = new System.Drawing.Point(220, 144);
            cancel.Size = new System.Drawing.Size(110, 32);

            UiHelper.StyleButton(ok, true);
            UiHelper.StyleButton(cancel, false);
            ok.Click += delegate(object s, EventArgs e) { OnOk(); };
            cancel.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(l1); Controls.Add(txtOld); Controls.Add(l2); Controls.Add(txtNew);
            Controls.Add(l3); Controls.Add(txtConfirm); Controls.Add(ok); Controls.Add(cancel);
        }

        private void OnOk()
        {
            if (requireOld && string.IsNullOrEmpty(txtOld.Text))
            {
                UiHelper.ShowError("请输入原密码。");
                return;
            }
            if (txtNew.Text.Length < 6)
            {
                UiHelper.ShowError("新密码至少 6 位。");
                return;
            }
            if (txtNew.Text != txtConfirm.Text)
            {
                UiHelper.ShowError("两次输入的新密码不一致。");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
