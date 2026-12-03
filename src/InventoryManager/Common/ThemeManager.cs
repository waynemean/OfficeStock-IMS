using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace InventoryManager.Common
{
    [DataContract]
    internal class ThemeSettings
    {
        [DataMember]
        public string Theme { get; set; }
    }

    public class ThemePalette
    {
        public string Key { get; set; }
        public string DisplayName { get; set; }
        public bool IsDark { get; set; }
        public Color Primary { get; set; }
        public Color Accent { get; set; }
        public Color Background { get; set; }
        public Color Surface { get; set; }
        public Color TextMain { get; set; }
        public Color Secondary { get; set; }
        public Color NavBackground { get; set; }
        public Color NavText { get; set; }
        public Color HeaderBackground { get; set; }
        public Color HeaderText { get; set; }
        public Color GridLine { get; set; }
        public Color AlternateRow { get; set; }
        public Color Selection { get; set; }
        public Color Success { get; set; }
        public Color Warning { get; set; }
        public Color Danger { get; set; }
    }

    /// <summary>
    /// 皮肤管理器：内置 3 款专业配色，切换持久化到 config/theme.json，并递归刷新已打开窗体。
    /// 控件通过 Tag 标记角色，例如 header / nav / card / primary / success / danger。
    /// </summary>
    public static class ThemeManager
    {
        private static readonly Dictionary<string, ThemePalette> Themes = new Dictionary<string, ThemePalette>();
        private static ThemePalette _current;
        private static readonly object Sync = new object();

        public static event EventHandler ThemeChanged;

        static ThemeManager()
        {
            Register(new ThemePalette
            {
                Key = "ClassicBlue", DisplayName = "经典蓝", IsDark = false,
                Primary = C(31, 78, 121), Accent = C(47, 128, 237),
                Background = C(243, 246, 250), Surface = Color.White,
                TextMain = C(31, 41, 55), Secondary = C(107, 114, 128),
                NavBackground = C(234, 240, 247), NavText = C(31, 78, 121),
                HeaderBackground = C(31, 78, 121), HeaderText = Color.White,
                GridLine = C(224, 230, 236), AlternateRow = C(247, 250, 252),
                Selection = C(219, 234, 254),
                Success = C(46, 125, 50), Warning = C(249, 168, 37), Danger = C(198, 40, 40)
            });
            Register(new ThemePalette
            {
                Key = "DeepSpace", DisplayName = "深空灰", IsDark = true,
                Primary = C(55, 65, 81), Accent = C(96, 165, 250),
                Background = C(17, 24, 39), Surface = C(31, 41, 55),
                TextMain = C(229, 231, 235), Secondary = C(156, 163, 175),
                NavBackground = C(17, 24, 39), NavText = C(209, 213, 219),
                HeaderBackground = C(31, 41, 55), HeaderText = C(229, 231, 235),
                GridLine = C(55, 65, 81), AlternateRow = C(38, 50, 68),
                Selection = C(30, 64, 175),
                Success = C(52, 211, 153), Warning = C(251, 191, 36), Danger = C(248, 113, 113)
            });
            Register(new ThemePalette
            {
                Key = "LightPro", DisplayName = "浅色专业", IsDark = false,
                Primary = C(15, 111, 207), Accent = C(59, 130, 246),
                Background = C(248, 250, 252), Surface = Color.White,
                TextMain = C(15, 23, 42), Secondary = C(100, 116, 139),
                NavBackground = C(241, 245, 249), NavText = C(15, 111, 207),
                HeaderBackground = Color.White, HeaderText = C(15, 23, 42),
                GridLine = C(226, 232, 240), AlternateRow = C(248, 250, 252),
                Selection = C(219, 234, 254),
                Success = C(5, 150, 105), Warning = C(217, 119, 6), Danger = C(220, 38, 38)
            });
        }

        public static ThemePalette Current
        {
            get
            {
                if (_current == null) _current = Themes["ClassicBlue"];
                return _current;
            }
        }

        public static IEnumerable<ThemePalette> AllThemes { get { return Themes.Values; } }

        public static void Initialize()
        {
            string key = "ClassicBlue";
            try
            {
                if (File.Exists(AppSettings.ThemeConfigPath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ThemeSettings));
                    using (FileStream stream = File.OpenRead(AppSettings.ThemeConfigPath))
                    {
                        ThemeSettings settings = serializer.ReadObject(stream) as ThemeSettings;
                        if (settings != null && !string.IsNullOrWhiteSpace(settings.Theme)) key = settings.Theme;
                    }
                }
            }
            catch (Exception ex) { AppLogger.Error(ex); }
            if (!Themes.ContainsKey(key)) key = "ClassicBlue";
            _current = Themes[key];
        }

        public static void SetTheme(string key)
        {
            if (!Themes.ContainsKey(key)) throw new InvalidOperationException("未知的皮肤：" + key);
            lock (Sync)
            {
                _current = Themes[key];
                try
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ThemeSettings));
                    using (FileStream stream = File.Create(AppSettings.ThemeConfigPath))
                    {
                        serializer.WriteObject(stream, new ThemeSettings { Theme = key });
                    }
                }
                catch (Exception ex) { AppLogger.Error(ex); }
            }
            EventHandler handler = ThemeChanged;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        public static void ApplyTo(Control root)
        {
            if (root == null) return;
            ApplyControl(root);
            foreach (Control child in root.Controls) ApplyTo(child);
        }

        private static void ApplyControl(Control control)
        {
            ThemePalette t = Current;
            string tag = control.Tag == null ? "" : control.Tag.ToString();

            if (!(control is DataGridView) && !(control is Form))
                control.Font = FontOf(control.Font, 10);

            if (control is Form)
            {
                control.BackColor = t.Background;
                control.ForeColor = t.TextMain;
            }
            else if (control is Panel)
            {
                if (tag == "header") control.BackColor = t.HeaderBackground;
                else if (tag == "nav") control.BackColor = t.NavBackground;
                else if (tag == "card") control.BackColor = t.Surface;
                else control.BackColor = t.Background;
                control.ForeColor = t.TextMain;
            }
            else if (control is Button)
            {
                Button button = (Button)control;
                bool primary = tag == "primary" || tag == "accent";
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.BackColor = tag == "danger" ? t.Danger : primary ? t.Accent : t.Surface;
                button.ForeColor = tag == "danger" || primary ? Color.White : t.TextMain;
            }
            else if (control is Label)
            {
                if (tag == "header-title" || tag == "header-user") control.ForeColor = t.HeaderText;
                else if (tag == "muted") control.ForeColor = t.Secondary;
                else if (tag == "nav") control.ForeColor = t.NavText;
                else control.ForeColor = t.TextMain;
                control.Font = FontOf(control.Font, 10);
            }
            else if (control is TextBox || control is ComboBox || control is NumericUpDown)
            {
                control.BackColor = t.Surface;
                control.ForeColor = t.TextMain;
            }
            else if (control is DataGridView)
            {
                bool editable = tag == "editable";
                UiHelper.StyleGrid((DataGridView)control, !editable);
            }
            else if (control is TabControl)
            {
                control.BackColor = t.Background;
                control.ForeColor = t.TextMain;
            }
            else if (control is TabPage)
            {
                control.BackColor = t.Surface;
                control.ForeColor = t.TextMain;
            }
            else if (control is GroupBox)
            {
                control.BackColor = t.Surface;
                control.ForeColor = t.TextMain;
            }
            else if (control is StatusStrip || control is MenuStrip)
            {
                control.BackColor = t.Surface;
                control.ForeColor = t.TextMain;
            }
        }

        private static Font FontOf(Font current, float defaultSize)
        {
            float size = current != null && current.Size >= 9 ? current.Size : defaultSize;
            FontStyle style = current != null ? current.Style : FontStyle.Regular;
            if (current != null && current.FontFamily.Name == "微软雅黑" && Math.Abs(current.Size - size) < 0.01f)
                return current;
            return new Font("微软雅黑", size, style);
        }

        private static void Register(ThemePalette palette) { Themes[palette.Key] = palette; }
        private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    }
}
