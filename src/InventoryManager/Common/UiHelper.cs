using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace InventoryManager.Common
{
    public static class UiHelper
    {
        public static Color Primary { get { return ThemeManager.Current.Primary; } }
        public static Color Accent { get { return ThemeManager.Current.Accent; } }
        public static Color Background { get { return ThemeManager.Current.Background; } }
        public static Color Surface { get { return ThemeManager.Current.Surface; } }
        public static Color TextMain { get { return ThemeManager.Current.TextMain; } }
        public static Color Secondary { get { return ThemeManager.Current.Secondary; } }
        public static Color Success { get { return ThemeManager.Current.Success; } }
        public static Color Warning { get { return ThemeManager.Current.Warning; } }
        public static Color Danger { get { return ThemeManager.Current.Danger; } }
        public static Color GridColorSafe { get { return ThemeManager.Current.GridLine; } }

        private static Icon _appIcon;
        /// <summary>加载嵌入的多尺寸程序图标（16/24/32/48/64/128/256），保证标题栏与任务栏显示一致。</summary>
        public static Icon AppIcon()
        {
            if (_appIcon == null)
            {
                try
                {
                    using (Stream stream = typeof(UiHelper).Assembly.GetManifestResourceStream("InventoryManager.app.ico"))
                    {
                        if (stream != null) _appIcon = new Icon(stream);
                    }
                }
                catch { }
                if (_appIcon == null)
                {
                    try { _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                    catch { _appIcon = SystemIcons.Application; }
                }
            }
            return _appIcon;
        }

        public static void StyleGrid(DataGridView grid, bool readOnly = true)
        {
            ThemePalette t = ThemeManager.Current;
            grid.BackgroundColor = t.Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = t.GridLine;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.ReadOnly = readOnly;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersDefaultCellStyle.BackColor = t.Primary;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            grid.ColumnHeadersHeight = 32;
            grid.DefaultCellStyle.Font = new Font("微软雅黑", 10F);
            grid.DefaultCellStyle.ForeColor = t.TextMain;
            grid.DefaultCellStyle.SelectionBackColor = t.Selection;
            grid.DefaultCellStyle.SelectionForeColor = t.TextMain;
            grid.RowsDefaultCellStyle.BackColor = t.Surface;
            grid.AlternatingRowsDefaultCellStyle.BackColor = t.AlternateRow;
            grid.EnableHeadersVisualStyles = false;
            if (!DoubleBuffered(grid)) SetDoubleBuffered(grid, true);
        }

        public static void StyleButton(Button button, bool primary)
        {
            ThemePalette t = ThemeManager.Current;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            button.Height = 34;
            button.BackColor = primary ? t.Accent : t.Surface;
            button.ForeColor = primary ? Color.White : t.TextMain;
            button.Cursor = Cursors.Hand;
            if (primary) button.Tag = "primary";
        }

        /// <summary>
        /// 将自动生成的列头替换为中文标题。
        /// </summary>
        public static void LocalizeGridColumns(DataGridView grid, params string[] headers)
        {
            if (grid == null) return;
            for (int i = 0; i < grid.Columns.Count && i < headers.Length; i++)
                grid.Columns[i].HeaderText = headers[i];
        }

        /// <summary>将指定列为金额列，统一显示两位小数右对齐。</summary>
        public static void FormatMoneyColumns(DataGridView grid, params string[] columnNames)
        {
            if (grid == null || columnNames == null) return;
            foreach (string name in columnNames)
            {
                if (!grid.Columns.Contains(name)) continue;
                grid.Columns[name].DefaultCellStyle.Format = "N2";
                grid.Columns[name].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        public static Panel CreateCard(string title)
        {
            Panel card = new Panel();
            card.BackColor = Surface;
            card.Tag = "card";
            card.Padding = new Padding(12);
            if (!string.IsNullOrEmpty(title))
            {
                Label label = new Label();
                label.Text = title;
                label.Font = new Font("微软雅黑", 12F, FontStyle.Bold);
                label.ForeColor = Primary;
                label.Dock = DockStyle.Top;
                label.Height = 28;
                card.Controls.Add(label);
            }
            return card;
        }

        public static Label CreateLabel(string text, int size, bool bold, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = new Font("微软雅黑", size, bold ? FontStyle.Bold : FontStyle.Regular);
            label.ForeColor = color;
            label.AutoSize = true;
            return label;
        }

        public static void ShowInfo(string message)
        {
            MessageBox.Show(message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowError(string message)
        {
            MessageBox.Show(message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool Confirm(string message)
        {
            return MessageBox.Show(message, "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private static bool DoubleBuffered(this Control control)
        {
            return control.GetType().GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic) != null;
        }

        private static void SetDoubleBuffered(Control control, bool value)
        {
            PropertyInfo property = control.GetType().GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (property != null) property.SetValue(control, value, null);
        }
    }
}
