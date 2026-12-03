using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    /// <summary>
    /// 主页数据视图：KPI 卡片、部门领用趋势图、快捷入口宫格、公告与新手引导。
    /// </summary>
    public partial class DashboardForm : Form
    {
        private FlowLayoutPanel kpiPanel;
        private Panel chartPanel;
        private FlowLayoutPanel shortcutsPanel;
        private Label lblNotice;
        private readonly Dictionary<string, string> _shortcutTargets = new Dictionary<string, string>
        {
            { "purchase_in", "purchase_in" }, { "issue_out", "issue_out" },
            { "stock_query", "query" }, { "stock_warning", "stock_warning" }, { "stock_take", "stock_take" },
            { "payable", "payable" }, { "supplier_reconcile", "supplier_reconcile" }, { "dept_consume", "dept_consume" },
            { "products", "products" }, { "departments", "departments" }, { "people", "people" }, { "suppliers", "suppliers" }, { "menu", "menu" }
        };

        public event EventHandler<string> Navigate;

        public DashboardForm()
        {
            Text = "首页";
            BackColor = UiHelper.Background;
            AutoScroll = true;
            BuildUi();
            RefreshData();
            ThemeManager.ThemeChanged += delegate { RefreshData(); };
            StockWarningSettings.ThresholdChanged += delegate { RefreshData(); };
        }

        private void BuildUi()
        {
            Panel root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };

            Label title = new Label { Text = "库存概览", Location = new Point(20, 16), Size = new Size(240, 36),
                Font = new Font("微软雅黑", 20, FontStyle.Bold), ForeColor = UiHelper.Primary };
            Label welcome = new Label { Location = new Point(20, 54), Size = new Size(480, 24),
                Font = new Font("微软雅黑", 10), ForeColor = UiHelper.Secondary };
            welcome.Text = "欢迎回来，" + AuthService.CurrentUserName + " · " + DateTime.Now.ToString("yyyy-MM-dd");

            kpiPanel = new FlowLayoutPanel { Location = new Point(20, 92), Size = new Size(950, 110), FlowDirection = FlowDirection.LeftToRight, WrapContents = true };

            chartPanel = new Panel { Location = new Point(20, 216), Size = new Size(600, 250), BackColor = UiHelper.Surface, Tag = "card" };
            Label chartTitle = new Label { Text = "部门领用趋势（近7天）", Dock = DockStyle.Top, Height = 32,
                Font = new Font("微软雅黑", 12, FontStyle.Bold), ForeColor = UiHelper.Primary, Padding = new Padding(12, 6, 0, 0) };
            chartPanel.Controls.Add(chartTitle);
            chartPanel.Paint += ChartPaint;

            Panel notice = new Panel { Location = new Point(636, 216), Size = new Size(334, 250), BackColor = UiHelper.Surface, Tag = "card", Padding = new Padding(14) };
            Label noticeTitle = new Label { Text = "公告 · 新手入门", Dock = DockStyle.Top, Height = 30,
                Font = new Font("微软雅黑", 12, FontStyle.Bold), ForeColor = UiHelper.Primary };
            notice.Controls.Add(noticeTitle);
            lblNotice = new Label { Text = NoticeText(), Location = new Point(14, 42), Size = new Size(306, 190),
                Font = new Font("微软雅黑", 10), ForeColor = UiHelper.TextMain };
            notice.Controls.Add(lblNotice);

            Label shortTitle = new Label { Text = "快捷功能", Location = new Point(20, 482), Size = new Size(200, 30),
                Font = new Font("微软雅黑", 14, FontStyle.Bold), ForeColor = UiHelper.Primary };
            shortcutsPanel = new FlowLayoutPanel { Location = new Point(20, 518), Size = new Size(950, 190), FlowDirection = FlowDirection.LeftToRight, WrapContents = true };

            root.Controls.Add(shortcutsPanel); root.Controls.Add(shortTitle);
            root.Controls.Add(chartPanel); root.Controls.Add(notice);
            root.Controls.Add(kpiPanel); root.Controls.Add(welcome); root.Controls.Add(title);
            Controls.Add(root);
        }

        private string NoticeText()
        {
            string file = AppSettings.NoticePath;
            if (System.IO.File.Exists(file))
            {
                try { return System.IO.File.ReadAllText(file, System.Text.Encoding.UTF8); }
                catch { }
            }
            return "① 商品档案：先建商品资料与成本价、预警值\n" +
                   "② 供应商档案：维护采购来源供应商\n" +
                   "③ 采购入库：选择供应商录入入库单，形成应付账款\n" +
                   "④ 部门领用：选择部门领用办公用品，自动扣减库存\n" +
                   "⑤ 库存盘点：录入实盘数，按盈亏调整库存\n" +
                   "⑥ 报表与财务：查看部门消耗、库存台账与应付账款\n\n" +
                   "常见问题见左侧「设置 → 帮助中心」。";
        }

        private void RefreshData()
        {
            BuildKpi();
            BuildShortcuts();
            chartPanel.Invalidate();
        }

        private void BuildKpi()
        {
            kpiPanel.Controls.Clear();
            DataTable table = DashboardService.GetKpi();
            if (table.Rows.Count == 0) return;
            DataRow row = table.Rows[0];
            double todayIssue = Convert.ToDouble(row["今日领用数量"]);
            double monthIssue = Convert.ToDouble(row["本月领用数量"]);
            double payable = Convert.ToDouble(row["应付余额"]);

            AddKpi("今日领用", todayIssue.ToString("0.##") + " 件", UiHelper.Accent);
            AddKpi("本月领用", monthIssue.ToString("0.##") + " 件", UiHelper.Success);
            AddKpi("应付余额", "¥" + payable.ToString("0.##"), UiHelper.Danger);
            AddKpi("部门数量", row.Table.Columns.Contains("部门数量") ? row["部门数量"].ToString() : "0", UiHelper.Warning);
            AddKpi("商品种类", row["商品种类"].ToString(), UiHelper.Primary);
            AddKpi("库存总量", Convert.ToDouble(row["库存总量"]).ToString("0.##"), UiHelper.Secondary);
            AddKpi("低库存预警", row.Table.Columns.Contains("低库存种类") ? row["低库存种类"].ToString() : "0", UiHelper.Danger);
        }

        private void AddKpi(string label, string value, Color color)
        {
            Panel card = new Panel { Size = new Size(150, 96), BackColor = UiHelper.Surface, Tag = "card", Margin = new Padding(0, 0, 12, 8) };
            Panel bar = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = color };
            bar.Tag = "card";
            card.Controls.Add(bar);
            card.Controls.Add(new Label { Text = label, Location = new Point(16, 14), Size = new Size(130, 24), ForeColor = UiHelper.Secondary, Font = new Font("微软雅黑", 9) });
            card.Controls.Add(new Label { Text = value, Location = new Point(16, 42), Size = new Size(130, 34), ForeColor = color, Font = new Font("微软雅黑", 15, FontStyle.Bold) });
            kpiPanel.Controls.Add(card);
        }

        private void BuildShortcuts()
        {
            shortcutsPanel.Controls.Clear();
            List<MenuShortcut> items = DashboardService.GetShortcuts();
            foreach (MenuShortcut item in items)
            {
                if (!item.Enabled) continue;
                Button b = new Button { Text = item.Title, Size = new Size(140, 56), Tag = "card", Cursor = Cursors.Hand };
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = UiHelper.GridColorSafe;
                b.BackColor = UiHelper.Surface;
                b.ForeColor = UiHelper.Primary;
                b.Font = new Font("微软雅黑", 10, FontStyle.Bold);
                string target = _shortcutTargets.ContainsKey(item.Key) ? _shortcutTargets[item.Key] : "";
                b.Click += delegate { if (Navigate != null && target.Length > 0) Navigate(this, target); };
                shortcutsPanel.Controls.Add(b);
            }
        }

        private void ChartPaint(object sender, PaintEventArgs e)
        {
            try
            {
                DataTable table = DashboardService.GetTrend(7);
                Panel p = (Panel)sender;
                ChartRenderer.DrawSalesTrend(e.Graphics, p.ClientRectangle, table, this.Font);
            }
            catch (Exception ex) { AppLogger.Error(ex); }
        }
    }
}
