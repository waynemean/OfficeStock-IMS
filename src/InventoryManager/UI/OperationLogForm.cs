using System;
using System.Drawing;
using System.Windows.Forms;
using InventoryManager.Common;
using InventoryManager.Data;

namespace InventoryManager.UI
{
    public partial class OperationLogForm : Form
    {
        private DataGridView dgv;
        private DateTimePicker dtFrom;
        private DateTimePicker dtTo;
        private TextBox txtKeyword;

        public OperationLogForm()
        {
            Text = "操作日志";
            BackColor = UiHelper.Background;
            ClientSize = new Size(900, 560);
            InitializeControls();
            LoadData();
        }

        private void InitializeControls()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 54;
            bar.BackColor = Color.White;
            bar.Padding = new Padding(12);

            Label l1 = new Label(); l1.Text = "从"; l1.Location = new Point(14, 18); l1.Size = new Size(24, 26);
            dtFrom = new DateTimePicker(); dtFrom.Location = new Point(40, 14); dtFrom.Size = new Size(120, 28);
            dtFrom.Format = DateTimePickerFormat.Short;
            dtFrom.MinDate = new DateTime(2000, 1, 1);
            dtFrom.MaxDate = new DateTime(2099, 12, 31);
            dtFrom.Value = DateTime.Today.AddDays(-30);
            Label l2 = new Label(); l2.Text = "到"; l2.Location = new Point(172, 18); l2.Size = new Size(24, 26);
            dtTo = new DateTimePicker(); dtTo.Location = new Point(198, 14); dtTo.Size = new Size(120, 28);
            dtTo.Format = DateTimePickerFormat.Short;
            dtTo.MinDate = new DateTime(2000, 1, 1);
            dtTo.MaxDate = new DateTime(2099, 12, 31);
            dtTo.Value = DateTime.Today;
            txtKeyword = new TextBox(); txtKeyword.Location = new Point(340, 14); txtKeyword.Size = new Size(180, 28);
            Button btnSearch = new Button(); btnSearch.Text = "查询"; btnSearch.Location = new Point(540, 12); btnSearch.Size = new Size(90, 32);
            UiHelper.StyleButton(btnSearch, true);
            btnSearch.Click += delegate(object s, EventArgs e) { LoadData(); };
            bar.Controls.Add(l1); bar.Controls.Add(dtFrom); bar.Controls.Add(l2); bar.Controls.Add(dtTo);
            bar.Controls.Add(txtKeyword); bar.Controls.Add(btnSearch);

            dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            UiHelper.StyleGrid(dgv);

            Controls.Add(dgv);
            Controls.Add(bar);
        }

        private void LoadData()
        {
            string from = dtFrom.Value.ToString("yyyy-MM-dd");
            string to = dtTo.Value.ToString("yyyy-MM-dd");
            dgv.DataSource = OperationLogRepository.Search(from, to, txtKeyword.Text, 2000);
        }
    }
}
