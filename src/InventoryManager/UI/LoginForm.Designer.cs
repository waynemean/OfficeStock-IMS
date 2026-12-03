namespace InventoryManager.UI
{
    partial class LoginForm
    {
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.TextBox txtUser;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Button btnLogin;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Label lblFooter;
        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.Panel panelBody;

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblUser = new System.Windows.Forms.Label();
            this.txtUser = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.btnLogin = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.lblFooter = new System.Windows.Forms.Label();
            this.panelTop = new System.Windows.Forms.Panel();
            this.panelBody = new System.Windows.Forms.Panel();
            this.panelTop.SuspendLayout();
            this.panelBody.SuspendLayout();
            this.SuspendLayout();

            this.panelTop.BackColor = System.Drawing.Color.FromArgb(31, 78, 121);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Height = 110;
            this.panelTop.Controls.Add(this.lblTitle);
            this.panelTop.Controls.Add(this.lblSubtitle);

            this.lblTitle.Text = "库存管理系统";
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Font = new System.Drawing.Font("微软雅黑", 22F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(36, 22);
            this.lblTitle.Size = new System.Drawing.Size(300, 40);

            this.lblSubtitle.Text = "Windows 7 及以上 · 单机版";
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(200, 220, 240);
            this.lblSubtitle.Font = new System.Drawing.Font("微软雅黑", 10F);
            this.lblSubtitle.Location = new System.Drawing.Point(38, 66);
            this.lblSubtitle.Size = new System.Drawing.Size(300, 24);

            this.panelBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelBody.BackColor = System.Drawing.Color.White;
            this.panelBody.Padding = new System.Windows.Forms.Padding(40, 30, 40, 20);
            this.panelBody.Controls.Add(this.lblUser);
            this.panelBody.Controls.Add(this.txtUser);
            this.panelBody.Controls.Add(this.lblPassword);
            this.panelBody.Controls.Add(this.txtPassword);
            this.panelBody.Controls.Add(this.btnLogin);
            this.panelBody.Controls.Add(this.btnCancel);
            this.panelBody.Controls.Add(this.lblFooter);

            this.lblUser.Text = "账号";
            this.lblUser.Location = new System.Drawing.Point(42, 36);
            this.lblUser.Size = new System.Drawing.Size(70, 26);
            this.lblUser.Font = new System.Drawing.Font("微软雅黑", 10F);

            this.txtUser.Location = new System.Drawing.Point(120, 32);
            this.txtUser.Size = new System.Drawing.Size(250, 30);
            this.txtUser.Font = new System.Drawing.Font("微软雅黑", 10F);
            this.txtUser.TabIndex = 1;

            this.lblPassword.Text = "密码";
            this.lblPassword.Location = new System.Drawing.Point(42, 86);
            this.lblPassword.Size = new System.Drawing.Size(70, 26);
            this.lblPassword.Font = new System.Drawing.Font("微软雅黑", 10F);

            this.txtPassword.Location = new System.Drawing.Point(120, 82);
            this.txtPassword.Size = new System.Drawing.Size(250, 30);
            this.txtPassword.Font = new System.Drawing.Font("微软雅黑", 10F);
            this.txtPassword.UseSystemPasswordChar = true;
            this.txtPassword.TabIndex = 2;

            this.btnLogin.Text = "登 录";
            this.btnLogin.Location = new System.Drawing.Point(120, 140);
            this.btnLogin.Size = new System.Drawing.Size(118, 34);
            this.btnLogin.TabIndex = 3;
            this.btnLogin.Click += new System.EventHandler(this.btnLogin_Click);

            this.btnCancel.Text = "退 出";
            this.btnCancel.Location = new System.Drawing.Point(252, 140);
            this.btnCancel.Size = new System.Drawing.Size(118, 34);
            this.btnCancel.TabIndex = 4;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);

            this.lblFooter.Text = "默认账号 admin / admin123，首次登录后请修改密码";
            this.lblFooter.ForeColor = System.Drawing.Color.FromArgb(107, 114, 128);
            this.lblFooter.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblFooter.Location = new System.Drawing.Point(42, 205);
            this.lblFooter.Size = new System.Drawing.Size(360, 30);

            this.ClientSize = new System.Drawing.Size(430, 330);
            this.Controls.Add(this.panelBody);
            this.Controls.Add(this.panelTop);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "登录 - 库存管理系统";
            this.AcceptButton = this.btnLogin;
            this.BackColor = System.Drawing.Color.White;
            this.panelTop.ResumeLayout(false);
            this.panelBody.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
