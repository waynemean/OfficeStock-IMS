using System;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class MainForm : Form
    {
        private DashboardForm _dashboard;

        public MainForm()
        {
            InitializeComponent();
            this.Icon = UiHelper.AppIcon();
            ThemeManager.ApplyTo(this);
            BuildNav();
            UiHelper.StyleButton(btnChangePassword, false);
            UiHelper.StyleButton(btnLogout, false);
            lblUser.Text = "当前用户：" + AuthService.CurrentUserName + "（" + AuthService.CurrentUser.Role + "）";
            ThemeManager.ThemeChanged += OnThemeChanged;
            OpenDashboard();
        }

        private void BuildNav()
        {
            panelNav.Controls.Clear();
            System.Collections.Generic.List<string[]> items = new System.Collections.Generic.List<string[]>
            {
                new[]{ "G", "主页" }, new[]{ "N", "btnDashboard", "数据概览", "1" },
                new[]{ "G", "采购" }, new[]{ "N", "btnStock", "采购入库" }, new[]{ "N", "btnSuppliers", "供应商档案" },
                new[]{ "G", "领用" }, new[]{ "N", "btnIssueOut", "部门领用" }, new[]{ "N", "btnDepartments", "部门档案" }, new[]{ "N", "btnPeople", "人员档案" },
                new[]{ "G", "库存" }, new[]{ "N", "btnQuery", "库存查询" }, new[]{ "N", "btnProducts", "商品档案" }, new[]{ "N", "btnWarning", "库存预警" }, new[]{ "N", "btnStockTake", "库存盘点" },
                new[]{ "G", "财务" }, new[]{ "N", "btnFinance", "应付账款" },
                new[]{ "G", "报表" }, new[]{ "N", "btnReports", "统计报表" },
                new[]{ "G", "系统" }, new[]{ "N", "btnMenu", "菜单自定义" }, new[]{ "N", "btnSettings", "设置" }, new[]{ "N", "btnHelp", "帮助中心" }
            };
            if (AuthService.IsAdmin)
            {
                items.Add(new[]{ "G", "管理" });
                items.Add(new[]{ "N", "btnUsers", "用户管理" });
                items.Add(new[]{ "N", "btnLogs", "操作日志" });
            }
            for (int i = items.Count - 1; i >= 0; i--)
            {
                string[] item = items[i];
                if (item[0] == "G") AddGroup(item[1]);
                else AddNav(item[1], item[2], item.Length > 3);
            }
        }

        private void AddGroup(string title)
        {
            Label label = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Font = new Font("微软雅黑", 9, FontStyle.Bold),
                ForeColor = UiHelper.Secondary,
                Tag = "muted"
            };
            panelNav.Controls.Add(label);
        }

        private void AddNav(string name, string text, bool primary)
        {
            Button button = new Button
            {
                Name = name,
                Text = text,
                Dock = DockStyle.Top,
                Height = 40,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 0, 0),
                Font = new Font("微软雅黑", 10),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = primary ? UiHelper.Accent : UiHelper.TextMain,
                Tag = "nav"
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += nav_Click;
            panelNav.Controls.Add(button);
        }

        private void nav_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;
            if (button == null) return;
            switch (button.Name)
            {
                case "btnDashboard": OpenDashboard(); break;
                case "btnStock": OpenChild(new StockInOutForm()); break;
                case "btnSuppliers": OpenChild(new SupplierManagementForm()); break;
                case "btnIssueOut": OpenChild(new IssueOutForm()); break;
                case "btnDepartments": OpenChild(new DepartmentManagementForm()); break;
                case "btnPeople": OpenChild(new PeopleManagementForm()); break;
                case "btnQuery": OpenChild(new StockQueryForm()); break;
                case "btnProducts": OpenChild(new ProductsForm()); break;
                case "btnWarning": OpenChild(new InventoryWarningForm()); break;
                case "btnStockTake": OpenChild(new StockTakeForm()); break;
                case "btnFinance": OpenChild(new FinanceForm()); break;
                case "btnReports": OpenChild(new ReportForm()); break;
                case "btnMenu": OpenChild(new MenuCustomizeForm()); break;
                case "btnSettings": OpenChild(new SettingsForm()); break;
                case "btnHelp": OpenChild(new HelpForm()); break;
                case "btnUsers": if (AuthService.IsAdmin) OpenChild(new UserManagementForm()); break;
                case "btnLogs": if (AuthService.IsAdmin) OpenChild(new OperationLogForm()); break;
            }
            Highlight(button.Name);
        }

        private void Highlight(string name)
        {
            foreach (Control control in panelNav.Controls)
            {
                Button b = control as Button;
                if (b == null) continue;
                b.BackColor = b.Name == name ? UiHelper.Accent : Color.Transparent;
                b.ForeColor = b.Name == name ? Color.White : (b.Tag != null && b.Tag.ToString() == "primary" ? UiHelper.Accent : UiHelper.TextMain);
            }
        }

        private void OpenDashboard()
        {
            _dashboard = new DashboardForm();
            _dashboard.Navigate += delegate(object s, string target)
            {
                if (target == "products") { OpenChild(new ProductsForm()); Highlight("btnProducts"); }
                else if (target == "purchase_in") { OpenChild(new StockInOutForm()); Highlight("btnStock"); }
                else if (target == "issue_out") { OpenChild(new IssueOutForm()); Highlight("btnIssueOut"); }
                else if (target == "stock") { OpenChild(new StockInOutForm()); Highlight("btnStock"); }
                else if (target == "query") { OpenChild(new StockQueryForm()); Highlight("btnQuery"); }
                else if (target == "stock_warning") { OpenChild(new InventoryWarningForm()); Highlight("btnWarning"); }
                else if (target == "stock_take") { OpenChild(new StockTakeForm()); Highlight("btnStockTake"); }
                else if (target == "menu") { OpenChild(new MenuCustomizeForm()); Highlight("btnMenu"); }
                else if (target == "departments") { OpenChild(new DepartmentManagementForm()); Highlight("btnDepartments"); }
                else if (target == "people") { OpenChild(new PeopleManagementForm()); Highlight("btnPeople"); }
                else if (target == "suppliers") { OpenChild(new SupplierManagementForm()); Highlight("btnSuppliers"); }
                else if (target == "payable" || target == "supplier_reconcile")
                {
                    FinanceForm form = new FinanceForm();
                    OpenChild(form);
                    form.SelectTab(target == "payable" ? 0 : 1);
                    Highlight("btnFinance");
                }
                else if (target == "dept_consume" || target == "reports") { OpenChild(new ReportForm()); Highlight("btnReports"); }
            };
            OpenChild(_dashboard);
            Highlight("btnDashboard");
        }

        private void OpenChild(Form child)
        {
            foreach (Control control in panelContent.Controls)
                if (control is Form) ((Form)control).Close();
            panelContent.Controls.Clear();
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
            child.Dock = DockStyle.Fill;
            panelContent.Controls.Add(child);
            child.Show();
            lblStatus.Text = "当前页面：" + child.Text;
            ThemeManager.ApplyTo(child);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ThemeManager.ApplyTo(this);
            ThemeManager.ApplyTo(panelNav);
            foreach (Control control in panelContent.Controls) ThemeManager.ApplyTo(control);
            BuildNav();
            if (_dashboard != null && !_dashboard.IsDisposed) Highlight("btnDashboard");
        }

        private void btnChangePassword_Click(object sender, EventArgs e)
        {
            ChangePasswordDialog dialog = new ChangePasswordDialog(true);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                AuthService.ChangePassword(dialog.OldPassword, dialog.NewPassword);
                UiHelper.ShowInfo("密码修改成功。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            AuthService.Logout();
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
