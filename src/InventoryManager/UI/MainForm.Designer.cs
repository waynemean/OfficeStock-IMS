namespace InventoryManager.UI
{
    partial class MainForm
    {
        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Button btnChangePassword;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.Panel panelNav;
        private System.Windows.Forms.Panel panelContent;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatus;

        private void InitializeComponent()
        {
            this.panelHeader = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblUser = new System.Windows.Forms.Label();
            this.btnChangePassword = new System.Windows.Forms.Button();
            this.btnLogout = new System.Windows.Forms.Button();
            this.panelNav = new System.Windows.Forms.Panel();
            this.panelContent = new System.Windows.Forms.Panel();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.panelHeader.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();

            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Height = 64;
            this.panelHeader.Tag = "header";
            this.panelHeader.Controls.Add(this.lblTitle);
            this.panelHeader.Controls.Add(this.lblUser);
            this.panelHeader.Controls.Add(this.btnChangePassword);
            this.panelHeader.Controls.Add(this.btnLogout);

            this.lblTitle.Text = "办公用品库存管理系统";
            this.lblTitle.Tag = "header-title";
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Font = new System.Drawing.Font("微软雅黑", 17F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(24, 16);
            this.lblTitle.Size = new System.Drawing.Size(300, 34);

            this.lblUser.Tag = "header-user";
            this.lblUser.ForeColor = System.Drawing.Color.FromArgb(220, 235, 250);
            this.lblUser.Font = new System.Drawing.Font("微软雅黑", 10F);
            this.lblUser.Location = new System.Drawing.Point(620, 22);
            this.lblUser.Size = new System.Drawing.Size(220, 26);
            this.lblUser.TextAlign = System.Drawing.ContentAlignment.MiddleRight;

            this.btnChangePassword.Text = "修改密码";
            this.btnChangePassword.Location = new System.Drawing.Point(850, 15);
            this.btnChangePassword.Size = new System.Drawing.Size(90, 34);
            this.btnChangePassword.Click += new System.EventHandler(this.btnChangePassword_Click);

            this.btnLogout.Text = "退出登录";
            this.btnLogout.Location = new System.Drawing.Point(948, 15);
            this.btnLogout.Size = new System.Drawing.Size(90, 34);
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);

            this.panelNav.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelNav.Width = 172;
            this.panelNav.Padding = new System.Windows.Forms.Padding(8);
            this.panelNav.Tag = "nav";
            this.panelNav.AutoScroll = true;

            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Padding = new System.Windows.Forms.Padding(0);
            this.panelContent.Tag = "card";

            this.statusStrip.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.statusStrip.Items.Add(this.lblStatus);
            this.lblStatus.Text = "就绪";
            this.lblStatus.Font = new System.Drawing.Font("微软雅黑", 9F);

            this.ClientSize = new System.Drawing.Size(1180, 720);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.panelNav);
            this.Controls.Add(this.panelHeader);
            this.Controls.Add(this.statusStrip);
            this.MinimumSize = new System.Drawing.Size(960, 600);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "办公用品库存管理系统 " + Common.AppVersion.Display;
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.panelHeader.ResumeLayout(false);
            this.statusStrip.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
