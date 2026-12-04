using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class ReportsForm : Form
    {
        private readonly ReportService _rep = new ReportService();

        public ReportsForm()
        {
            Text = "Reports & Analytics"; WindowState = FormWindowState.Maximized; BackColor = Theme.LightBg; Font = Theme.FontNormal;

            var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11) };
            tabs.TabPages.Add(RangeTab("Daily Sales", _rep.DailySales));
            tabs.TabPages.Add(RangeTab("Top Products", (f, t) => _rep.TopProducts(f, t)));
            tabs.TabPages.Add(RangeTab("Sales By Category", _rep.SalesByCategory));
            tabs.TabPages.Add(LowStockTab());
            Controls.Add(tabs);
        }

        private TabPage RangeTab(string caption, Func<DateTime, DateTime, DataTable> fetch)
        {
            var page = new TabPage(caption) { Padding = new Padding(15), BackColor = Theme.LightBg };
            var bar = new Panel { Dock = DockStyle.Top, Height = 50 };
            var from = new DateTimePicker { Location = new Point(10, 12), Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-7) };
            var to = new DateTimePicker { Location = new Point(170, 12), Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };

            var btn = new Button { Text = "Run Report", Location = new Point(320, 8), Size = new Size(100, 30) };
            Theme.StyleButton(btn, Theme.Primary);

            var grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(grid);

            btn.Click += (s, e) => { try { grid.DataSource = fetch(from.Value.Date, to.Value.Date); FormatMoney(grid); } catch (Exception ex) { MessageBox.Show(ex.Message, caption); } };

            bar.Controls.AddRange(new Control[] { from, to, btn });
            page.Controls.Add(grid); page.Controls.Add(bar); btn.PerformClick(); return page;
        }

        private TabPage LowStockTab()
        {
            var page = new TabPage("Low Stock") { Padding = new Padding(15), BackColor = Theme.LightBg };
            var bar = new Panel { Dock = DockStyle.Top, Height = 50 };
            var btn = new Button { Text = "Refresh", Location = new Point(10, 8), Size = new Size(100, 30) };
            Theme.StyleButton(btn, Theme.Primary);

            var grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(grid);

            btn.Click += (s, e) => { try { grid.DataSource = _rep.LowStock(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Low Stock"); } };
            bar.Controls.Add(btn); page.Controls.Add(grid); page.Controls.Add(bar); btn.PerformClick(); return page;
        }

        private void FormatMoney(DataGridView grid)
        {
            foreach (DataGridViewColumn col in grid.Columns)
            {
                var n = col.Name.ToLowerInvariant();
                if (n.Contains("revenue") || n.Contains("total") || n.Contains("amount")) col.DefaultCellStyle.Format = "C2";
            }
        }
    }
}