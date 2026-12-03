using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Models;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class MenuCustomizeForm : Form
    {
        private DataGridView dgv;
        private List<MenuShortcut> _items;

        public MenuCustomizeForm()
        {
            Text = "菜单自定义";
            BackColor = UiHelper.Background;
            ClientSize = new Size(700, 520);
            _items = MenuConfigService.GetAll();
            BuildUi();
            Bind();
        }

        private void BuildUi()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiHelper.Surface };
            bar.Tag = "card";
            Button save = B("保存", 20, delegate { OnSave(); }, true);
            Button reset = B("恢复默认", 130, delegate { OnReset(); }, false);
            bar.Controls.Add(save); bar.Controls.Add(reset);
            bar.Controls.Add(new Label { Text = "可修改名称、排序和是否启用", Location = new Point(260, 17), Size = new Size(400, 26), ForeColor = UiHelper.Secondary });

            dgv = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.StyleGrid(dgv);
            dgv.ReadOnly = false;
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "标识", Width = 150, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "显示名称", Width = 180 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "排序", Width = 80 });
            dgv.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "启用", Width = 70 });

            Controls.Add(dgv); Controls.Add(bar);
        }

        private Button B(string text, int x, EventHandler click, bool primary)
        {
            Button b = new Button { Text = text, Location = new Point(x, 12), Size = new Size(100, 32) };
            UiHelper.StyleButton(b, primary);
            b.Click += click;
            return b;
        }

        private void Bind()
        {
            dgv.Rows.Clear();
            foreach (MenuShortcut item in _items)
                dgv.Rows.Add(item.Key, item.Title, item.SortOrder, item.Enabled);
        }

        private void OnSave()
        {
            for (int i = 0; i < _items.Count && i < dgv.Rows.Count; i++)
            {
                DataGridViewRow row = dgv.Rows[i];
                _items[i].Title = Convert.ToString(row.Cells[1].Value);
                int sort; int.TryParse(Convert.ToString(row.Cells[2].Value), out sort);
                _items[i].SortOrder = sort;
                _items[i].Enabled = Convert.ToBoolean(row.Cells[3].Value);
            }
            try { MenuConfigService.Save(_items); UiHelper.ShowInfo("菜单配置已保存。"); }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void OnReset()
        {
            if (!UiHelper.Confirm("确定恢复默认菜单配置？")) return;
            try
            {
                MenuConfigService.ResetDefault();
                _items = MenuConfigService.GetAll();
                Bind();
                UiHelper.ShowInfo("已恢复默认配置。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }
    }
}
