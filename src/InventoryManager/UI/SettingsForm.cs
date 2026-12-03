using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Services;

namespace InventoryManager.UI
{
    public partial class SettingsForm : Form
    {
        private ComboBox cboTheme;
        private NumericUpDown numGlobalWarning;
        private Label lblVersion, lblPaths, lblBackupStatus;
        private ListBox lstBackups;

        public SettingsForm()
        {
            Text = "设置";
            BackColor = UiHelper.Background;
            ClientSize = new Size(760, 760);
            BuildUi();
            RefreshBackups();
        }

        private void BuildUi()
        {
            Panel card = new Panel { Dock = DockStyle.Top, Height = 180, BackColor = UiHelper.Surface, Tag = "card", Padding = new Padding(20) };
            card.Controls.Add(new Label { Text = "界面皮肤", Location = new Point(20, 16), Size = new Size(200, 28),
                Font = new Font("微软雅黑", 14, FontStyle.Bold), ForeColor = UiHelper.Primary });

            cboTheme = new ComboBox { Location = new Point(20, 54), Size = new Size(240, 30), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "DisplayName" };
            foreach (ThemePalette theme in ThemeManager.AllThemes) cboTheme.Items.Add(theme);
            foreach (ThemePalette theme in ThemeManager.AllThemes)
                if (theme.Key == CurrentKey()) { cboTheme.SelectedItem = theme; break; }
            cboTheme.SelectedIndexChanged += delegate
            {
                ThemePalette theme = cboTheme.SelectedItem as ThemePalette;
                if (theme == null) return;
                ThemeManager.SetTheme(theme.Key);
                ApplyThemeToAllForms();
                UiHelper.ShowInfo("皮肤已切换为「" + theme.DisplayName + "」，设置已保存。");
            };
            card.Controls.Add(cboTheme);
            card.Controls.Add(new Label { Text = "切换后立即对所有页面生效，并保存到 config/theme.json", Location = new Point(20, 92), Size = new Size(560, 26), ForeColor = UiHelper.Secondary });

            Button help = new Button { Text = "帮助中心", Location = new Point(20, 132), Size = new Size(120, 32) };
            UiHelper.StyleButton(help, false);
            help.Click += delegate { new HelpForm().ShowDialog(this); };
            card.Controls.Add(help);

            Panel warning = new Panel { Dock = DockStyle.Top, Height = 140, BackColor = UiHelper.Surface, Tag = "card", Padding = new Padding(20) };
            warning.Controls.Add(new Label { Text = "库存预警", Location = new Point(20, 12), Size = new Size(260, 28),
                Font = new Font("微软雅黑", 14, FontStyle.Bold), ForeColor = UiHelper.Primary });
            warning.Controls.Add(new Label { Text = "全局预警阈值", Location = new Point(20, 50), Size = new Size(110, 26), ForeColor = UiHelper.TextMain });
            numGlobalWarning = new NumericUpDown
            {
                Location = new Point(130, 46), Size = new Size(140, 30),
                Minimum = 0, Maximum = 999999, DecimalPlaces = 2
            };
            numGlobalWarning.Value = Math.Min(numGlobalWarning.Maximum,
                Math.Max(numGlobalWarning.Minimum, (decimal)StockWarningSettings.GlobalWarningStock));
            warning.Controls.Add(numGlobalWarning);
            Button btnSaveWarning = new Button { Text = "保存阈值", Location = new Point(630, 44), Size = new Size(100, 34) };
            UiHelper.StyleButton(btnSaveWarning, true);
            btnSaveWarning.Click += delegate { OnSaveWarning(); };
            warning.Controls.Add(btnSaveWarning);
            warning.Controls.Add(new Label
            {
                Text = "0 表示仅在库存为 0 时预警。商品档案中设置了单独预警值的商品优先使用自己的阈值；否则使用此全局阈值。",
                Location = new Point(20, 84), Size = new Size(700, 26), ForeColor = UiHelper.Secondary
            });

            Panel backup = new Panel { Dock = DockStyle.Top, Height = 250, BackColor = UiHelper.Surface, Tag = "card", Padding = new Padding(20) };
            backup.Controls.Add(new Label { Text = "数据备份与恢复", Location = new Point(20, 12), Size = new Size(260, 28),
                Font = new Font("微软雅黑", 14, FontStyle.Bold), ForeColor = UiHelper.Primary });
            Button btnBackup = new Button { Text = "一键备份", Location = new Point(20, 48), Size = new Size(120, 34) };
            UiHelper.StyleButton(btnBackup, true);
            btnBackup.Click += delegate
            {
                try
                {
                    string file = BackupService.CreateBackup();
                    RefreshBackups();
                    lblBackupStatus.Text = "备份成功：" + Path.GetFileName(file);
                    UiHelper.ShowInfo("备份成功！\r\n" + file);
                }
                catch (Exception ex) { UiHelper.ShowError(ex.Message); }
            };
            backup.Controls.Add(btnBackup);

            Button btnRestore = new Button { Text = "恢复选中备份", Location = new Point(150, 48), Size = new Size(130, 34) };
            UiHelper.StyleButton(btnRestore, false);
            btnRestore.Click += delegate
            {
                if (lstBackups.SelectedItem == null) { UiHelper.ShowError("请先选择一个备份文件。"); return; }
                string file = lstBackups.SelectedItem.ToString();
                if (!UiHelper.Confirm("确定恢复备份「" + Path.GetFileName(file) + "」？\r\n\r\n" +
                    "当前数据库会先自动备份，恢复后需重启程序生效。")) return;
                if (!UiHelper.Confirm("此操作会覆盖当前数据，且不可撤销。确定继续吗？")) return;
                try
                {
                    BackupService.Restore(file);
                    UiHelper.ShowInfo("恢复成功！请关闭并重新启动程序以使数据生效。");
                }
                catch (Exception ex) { UiHelper.ShowError(ex.Message); }
            };
            backup.Controls.Add(btnRestore);

            Button btnOpenDir = new Button { Text = "打开备份目录", Location = new Point(290, 48), Size = new Size(130, 34) };
            UiHelper.StyleButton(btnOpenDir, false);
            btnOpenDir.Click += delegate
            {
                try { System.Diagnostics.Process.Start("explorer.exe", AppSettings.BackupDir); }
                catch (Exception ex) { UiHelper.ShowError(ex.Message); }
            };
            backup.Controls.Add(btnOpenDir);

            lstBackups = new ListBox { Location = new Point(20, 92), Size = new Size(500, 100) };
            backup.Controls.Add(lstBackups);
            lblBackupStatus = new Label { Text = "备份列表（最新在前）", Location = new Point(20, 202), Size = new Size(560, 26), ForeColor = UiHelper.Secondary };
            backup.Controls.Add(lblBackupStatus);

            Panel info = new Panel { Dock = DockStyle.Fill, BackColor = UiHelper.Background, Padding = new Padding(20) };
            lblVersion = new Label { Text = "版本：" + AppVersion.Display + "    数据库目标版本：v" + AppVersion.DatabaseTargetVersion,
                Location = new Point(20, 8), Size = new Size(700, 30), ForeColor = UiHelper.TextMain, Font = new Font("微软雅黑", 11, FontStyle.Bold) };
            lblPaths = new Label { Location = new Point(20, 42), Size = new Size(700, 200), ForeColor = UiHelper.TextMain, Font = new Font("微软雅黑", 10) };
            lblPaths.Text =
                "程序目录：" + AppSettings.AppDir + "\r\n" +
                "数据库：" + AppSettings.DbPath + "\r\n" +
                "备份目录：" + AppSettings.BackupDir + "\r\n" +
                "配置目录：" + AppSettings.ConfigDir + "\r\n" +
                "日志目录：" + AppSettings.LogDir + "\r\n" +
                "导出目录：" + AppSettings.ExportDir + "\r\n\r\n" +
                "升级说明：将新版程序文件覆盖到本目录后重新启动即可。系统会自动迁移数据库结构，\r\n" +
                "保留已修改的密码、已导入的测试数据、业务数据和导出文件，无需重复操作。";
            info.Controls.Add(lblVersion); info.Controls.Add(lblPaths);

            Controls.Add(info); Controls.Add(backup); Controls.Add(warning); Controls.Add(card);
        }

        private void OnSaveWarning()
        {
            try
            {
                StockWarningSettings.SetGlobalWarningStock((double)numGlobalWarning.Value);
                UiHelper.ShowInfo("全局预警阈值已保存，首页与库存预警页已刷新。");
            }
            catch (Exception ex) { UiHelper.ShowError(ex.Message); }
        }

        private void RefreshBackups()
        {
            lstBackups.Items.Clear();
            foreach (string file in BackupService.ListBackups()) lstBackups.Items.Add(file);
        }

        private string CurrentKey() { return ThemeManager.Current.Key; }

        private void ApplyThemeToAllForms()
        {
            foreach (Form form in Application.OpenForms)
            {
                ThemeManager.ApplyTo(form);
                form.Refresh();
            }
        }
    }
}
