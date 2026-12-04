using System;
using System.Drawing;
using System.Windows.Forms;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class MainForm : Form
    {
        private Label _lblToday, _lblOrders, _lblLow, _lblActive;
        private Panel _contentPanel;

        public MainForm()
        {
            Text = "Enterprise POS — Dashboard";
            WindowState = FormWindowState.Maximized;
            BackColor = Theme.LightBg;
            Font = Theme.FontNormal;

            // IMPORTANT: Add Content FIRST, then SideNav. 
            // This ensures the SideNav sits on top and pushes the content to the right.
            BuildContent();
            BuildSideNav();

            RefreshDashboard();
        }

        private void BuildSideNav()
        {
            var nav = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Theme.DarkBg };

            var logo = new Label { Text = "Enterprise POS", ForeColor = Color.White, Font = Theme.FontH2, AutoSize = true, Location = new Point(20, 30) };
            var user = new Label { Text = $"{Session.CurrentUser.FullName}\n{Session.CurrentUser.RoleName}", ForeColor = Theme.TextMuted, Font = Theme.FontNormal, AutoSize = true, Location = new Point(20, 70) };

            nav.Controls.Add(logo);
            nav.Controls.Add(user);

            int yPos = 130;
            AddNavButton(nav, "📊  Dashboard", ref yPos, () => { /* Already here */ });
            AddNavButton(nav, "🛒  New Sale", ref yPos, () => OpenPOS());

            if (Session.CurrentUser.IsManager)
            {
                AddNavButton(nav, "📦  Products", ref yPos, () => OpenProducts());
                AddNavButton(nav, "🗃️  Inventory", ref yPos, () => OpenInventory());
                AddNavButton(nav, "📈  Reports", ref yPos, () => OpenReports());
            }
            if (Session.CurrentUser.IsAdmin)
            {
                AddNavButton(nav, "👥  Users", ref yPos, () => OpenUsers());
            }

            Controls.Add(nav);
        }

        private void AddNavButton(Panel nav, string text, ref int y, Action action)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(0, y),
                Size = new Size(220, 50),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.LightGray,
                Font = Theme.FontBold,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Theme.Primary;
            btn.Click += (s, e) => action();
            nav.Controls.Add(btn);
            y += 50;
        }

        private void BuildContent()
        {
            // Dock = Fill means this panel takes up all remaining space
            _contentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30) };

            // 1. Create the Cards Layout
            var cardsHost = new TableLayoutPanel { Dock = DockStyle.Top, Height = 140, ColumnCount = 4, RowCount = 1 };
            for (int i = 0; i < 4; i++) cardsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            _lblToday = CreateCard(cardsHost, 0, "Today's Sales", "$0.00", Theme.Success);
            _lblOrders = CreateCard(cardsHost, 1, "Orders Today", "0", Theme.Primary);
            _lblLow = CreateCard(cardsHost, 2, "Low Stock Items", "0", Theme.Danger);
            _lblActive = CreateCard(cardsHost, 3, "Active Products", "0", Color.FromArgb(139, 92, 246));

            // 2. Create the Title
            var title = new Label { Text = "Today's Overview", Font = Theme.FontH1, ForeColor = Theme.TextMain, Dock = DockStyle.Top, Height = 60 };

            // 3. Add them in REVERSE order so Title is above Cards
            _contentPanel.Controls.Add(cardsHost);
            _contentPanel.Controls.Add(title);

            Controls.Add(_contentPanel);
        }

        private Label CreateCard(TableLayoutPanel host, int col, string title, string initial, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(10) };
            p.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, p.ClientRectangle, Color.FromArgb(229, 231, 235), ButtonBorderStyle.Solid);

            var t = new Label { Text = title, ForeColor = Theme.TextMuted, Font = Theme.FontBold, Dock = DockStyle.Top, Height = 40, Padding = new Padding(15, 15, 0, 0) };
            var v = new Label { Text = initial, Font = new Font("Segoe UI", 28, FontStyle.Bold), ForeColor = accent, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 15, 10) };

            p.Controls.Add(v); p.Controls.Add(t);
            host.Controls.Add(p, col, 0);
            return v;
        }

        private void RefreshDashboard()
        {
            try
            {
                var dt = new ReportService().Dashboard();
                if (dt.Rows.Count > 0)
                {
                    var r = dt.Rows[0];
                    _lblToday.Text = ((decimal)r["TodaySales"]).ToString("C2");
                    _lblOrders.Text = r["TodayOrders"].ToString();
                    _lblLow.Text = r["LowStockCount"].ToString();
                    _lblActive.Text = r["ActiveProducts"].ToString();
                }
            }
            catch { }
        }

        private void OpenPOS(object s = null, EventArgs e = null) { using (var f = new POSForm()) f.ShowDialog(this); RefreshDashboard(); }
        private void OpenProducts(object s = null, EventArgs e = null) { using (var f = new ProductsForm()) f.ShowDialog(this); RefreshDashboard(); }
        private void OpenInventory(object s = null, EventArgs e = null) { using (var f = new InventoryForm()) f.ShowDialog(this); RefreshDashboard(); }
        private void OpenReports(object s = null, EventArgs e = null) { using (var f = new ReportsForm()) f.ShowDialog(this); }
        private void OpenUsers(object s = null, EventArgs e = null) { using (var f = new UsersForm()) f.ShowDialog(this); }
    }
}