using System;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;

namespace InventoryManager.UI
{
    public partial class HelpForm : Form
    {
        public HelpForm()
        {
            Text = "帮助中心";
            BackColor = UiHelper.Background;
            ClientSize = new Size(800, 560);
            BuildUi();
        }

        private void BuildUi()
        {
            TabControl tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.Controls.Add(Page("新手入门", Steps()));
            tabs.Controls.Add(Page("常见问题", Faq()));
            Controls.Add(tabs);
        }

        private TabPage Page(string title, string content)
        {
            TabPage page = new TabPage(title);
            page.BackColor = UiHelper.Surface;
            TextBox text = new TextBox
            {
                Text = content,
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = UiHelper.Surface,
                ForeColor = UiHelper.TextMain,
                Font = new Font("微软雅黑", 10),
                Padding = new Padding(10)
            };
            page.Controls.Add(text);
            return page;
        }

        private string Steps()
        {
            return
                "【新手入门 6 步】\r\n\r\n" +
                "1. 部门档案：维护单位内部各部门名称与编码。\r\n\r\n" +
                "2. 商品档案：新增办公用品，填写编码、名称、规格、单位、成本价与库存预警值；也可用 Excel 批量导入。\r\n\r\n" +
                "3. 供应商档案：维护办公用品采购来源的供应商信息。\r\n\r\n" +
                "4. 采购入库：选择供应商录入入库单，保存后库存增加，并在「应付账款」中形成应付余额。\r\n\r\n" +
                "5. 部门领用：选择领用部门、填写领用人、录入商品后保存，自动扣减库存并生成领用单。\r\n\r\n" +
                "6. 库存盘点与报表：新建盘点单录入实盘数，完成后按盈亏调整库存；在「统计报表」查看台账、流水、期间汇总与部门消耗。\r\n\r\n" +
                "提示：登录后默认进入主页数据视图，可查看库存指标、领用趋势图与快捷入口。";
        }

        private string Faq()
        {
            return
                "【常见问题】\r\n\r\n" +
                "Q：升级后我的密码和导入的数据还在吗？\r\n" +
                "A：在。升级只替换程序文件，数据库 officestock.db、config 配置、logs 日志和 exports 导出都不会被覆盖；启动时会自动迁移结构并先备份数据库到 backups 目录。\r\n\r\n" +
                "Q：部门领用会立即扣减库存吗？\r\n" +
                "A：会。保存领用单时即按明细扣减库存并写入出入库流水，同时生成领用单号，可在「部门消耗」报表中按部门、领用人与商品汇总。\r\n\r\n" +
                "Q：领用人和操作人有什么区别？\r\n" +
                "A：领用人是实际领取物品的责任人（必填，从「人员档案」下拉选择），操作人是登录系统录入单据的账号。两者分别记录，便于追溯到人。历史单据若未填写领用人会显示「未记录」，可在历史领用单列表中按领用人姓名搜索。\r\n\r\n" +
                "Q：能不能批量导入部门、人员、供应商、商品？\r\n" +
                "A：可以。进入对应档案页面，先点「下载模板」按表头填写 Excel，再点「导入 Excel」即可。重复编码/名称自动跳过，不覆盖已有数据。人员导入时「所属部门」需与已有部门名称一致。\r\n\r\n" +
                "Q：库存盘点完成后库存会自动调整吗？\r\n" +
                "A：会。完成盘点时系统会按「实盘数量 - 账面数量」的差额自动调整库存，并写入一条「盘点调整」流水。仅「进行中」的盘点单可修改或删除。\r\n\r\n" +
                "Q：应付账款是怎么算出来的？\r\n" +
                "A：应付余额 = 采购入库金额合计（数量 × 成本价）- 已登记付款金额，可在「应付账款」查看并在「供应商对账」查看明细。\r\n\r\n" +
                "Q：如何切换皮肤？\r\n" +
                "A：左侧「设置」中可切换经典蓝、深空灰、浅色专业三款皮肤，切换后对所有页面生效并自动保存。\r\n\r\n" +
                "Q：数据如何备份？\r\n" +
                "A：关闭程序后复制目录下的 officestock.db 即可；恢复时覆盖原文件再启动。\r\n\r\n" +
                "Q：首页快捷入口能改吗？\r\n" +
                "A：可以。在首页点击「菜单自定义」，可修改名称、排序和启用状态。";
        }
    }
}
