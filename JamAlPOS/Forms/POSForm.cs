using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Data.SqlClient;
using JamAlPOS.Models;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class POSForm : Form
    {
        private readonly LinqCatalogService _catalog = new LinqCatalogService();
        private readonly OrderService _orders = new OrderService();

        private TextBox _txtSearch, _txtBarcode;
        private ComboBox _cboCategory, _cboCustomer, _cboPayment;
        private DataGridView _dgProducts, _dgCart;
        private NumericUpDown _nudDiscount, _nudTax, _nudPaid;
        private Label _lblSub, _lblTax, _lblDisc, _lblTotal, _lblChange;

        private readonly List<CartItem> _cart = new List<CartItem>();
        private bool _suppressCartEvent;

        public POSForm()
        {
            Text = "Point of Sale";
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.LightBg;
            Font = Theme.FontNormal;

            BuildLayout();
            LoadCategories();
            LoadCustomers();
            LoadCatalog();
            RefreshCart();

            Shown += (s, e) => _txtBarcode.Focus();
        }

        private void BuildLayout()
        {
            // LEFT SIDE (Catalog)
            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
            var topBar = new Panel { Dock = DockStyle.Top, Height = 60 };

            _txtBarcode = new TextBox { Location = new Point(0, 10), Width = 220, Font = new Font("Segoe UI", 12) };
            Placeholder.Apply(_txtBarcode, "Scan Barcode...");
            _txtBarcode.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddByBarcode(); } };

            _txtSearch = new TextBox { Location = new Point(230, 10), Width = 250, Font = Theme.FontNormal };
            Placeholder.Apply(_txtSearch, "Search by name or SKU...");
            _txtSearch.TextChanged += (s, e) => LoadCatalog();

            _cboCategory = new ComboBox { Location = new Point(490, 10), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.FontNormal };
            _cboCategory.SelectedIndexChanged += (s, e) => LoadCatalog();

            var btnAdd = new Button { Text = "+ Add Item", Location = new Point(680, 8), Size = new Size(120, 34) };
            Theme.StyleButton(btnAdd, Theme.Primary);
            btnAdd.Click += (s, e) => AddSelectedProduct();

            topBar.Controls.AddRange(new Control[] { _txtBarcode, _txtSearch, _cboCategory, btnAdd });

            _dgProducts = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(_dgProducts);
            _dgProducts.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) AddSelectedProduct(); };

            left.Controls.Add(_dgProducts);
            left.Controls.Add(topBar);

            // RIGHT SIDE (Cart)
            var right = new Panel { Dock = DockStyle.Right, Width = 450, BackColor = Color.White, Padding = new Padding(20) };
            right.Paint += (s, e) => e.Graphics.DrawLine(Pens.LightGray, 0, 0, 0, right.Height);

            var lblCart = new Label { Text = "Current Order", Font = Theme.FontH2, Dock = DockStyle.Top, Height = 40, ForeColor = Theme.TextMain };
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 360 };

            var payRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 50, ColumnCount = 2 };
            _cboCustomer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.FontNormal, Margin = new Padding(0, 5, 10, 5) };
            _cboPayment = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.FontNormal, Margin = new Padding(0, 5, 0, 5) };
            _cboPayment.Items.AddRange(new[] { "Cash", "Card", "Mobile" });
            _cboPayment.SelectedIndex = 0;
            payRow.Controls.Add(_cboCustomer, 0, 0); payRow.Controls.Add(_cboPayment, 1, 0);

            var calc = new TableLayoutPanel { Dock = DockStyle.Top, Height = 60, ColumnCount = 3 };
            _nudDiscount = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Maximum = 1000000, Font = Theme.FontNormal, Margin = new Padding(0, 5, 5, 5) };
            _nudTax = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Maximum = 100, Font = Theme.FontNormal, Margin = new Padding(5, 5, 5, 5) };
            _nudPaid = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Maximum = 1000000, Font = new Font("Segoe UI", 12, FontStyle.Bold), Margin = new Padding(5, 5, 0, 5) };

            _nudDiscount.ValueChanged += (s, e) => RecomputeTotals();
            _nudTax.ValueChanged += (s, e) => RecomputeTotals();
            _nudPaid.ValueChanged += (s, e) => RecomputeTotals();
            calc.Controls.Add(_nudDiscount, 0, 0); calc.Controls.Add(_nudTax, 1, 0); calc.Controls.Add(_nudPaid, 2, 0);

            var totals = new Panel { Dock = DockStyle.Top, Height = 120, Padding = new Padding(0, 10, 0, 10) };
            _lblSub = MakeTotal("Subtotal", new Point(0, 0));
            _lblDisc = MakeTotal("Discount", new Point(0, 25));
            _lblTax = MakeTotal("Tax", new Point(0, 50));
            _lblTotal = MakeTotal("TOTAL", new Point(0, 80), true);
            totals.Controls.AddRange(new Control[] { _lblSub, _lblDisc, _lblTax, _lblTotal });

            _lblChange = new Label { Dock = DockStyle.Top, Height = 40, Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Theme.Success, TextAlign = ContentAlignment.MiddleRight, Text = "Change: $0.00" };

            var actions = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 60, ColumnCount = 2 };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));

            var btnRemove = new Button { Text = "Remove", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 5, 0) };
            Theme.StyleButton(btnRemove, Theme.Danger);
            btnRemove.Click += (s, e) => RemoveSelected();

            var btnCheckout = new Button { Text = "PAY (F12)", Dock = DockStyle.Fill, Margin = new Padding(5, 0, 0, 0), Font = new Font("Segoe UI", 12, FontStyle.Bold) };
            Theme.StyleButton(btnCheckout, Theme.Success);
            btnCheckout.Click += (s, e) => Checkout();

            actions.Controls.Add(btnRemove, 0, 0);
            actions.Controls.Add(btnCheckout, 1, 0);

            footer.Controls.Add(actions);
            footer.Controls.Add(_lblChange);
            footer.Controls.Add(totals);
            footer.Controls.Add(calc);
            footer.Controls.Add(payRow);

            // --- CART GRID SETUP ---
            _dgCart = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(_dgCart);
            _dgCart.EditMode = DataGridViewEditMode.EditOnEnter;

            // Manually create columns so we can control ReadOnly
            _dgCart.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductId", Visible = false });
            _dgCart.Columns.Add(new DataGridViewTextBoxColumn { Name = "Product", HeaderText = "Product", ReadOnly = true, FillWeight = 220 });
            _dgCart.Columns.Add(new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "Price", ReadOnly = true, FillWeight = 80, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
            _dgCart.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", HeaderText = "Qty", ReadOnly = false, FillWeight = 70, DefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.AliceBlue, Font = Theme.FontBold, Alignment = DataGridViewContentAlignment.MiddleCenter } });
            _dgCart.Columns.Add(new DataGridViewTextBoxColumn { Name = "LineTotal", HeaderText = "Total", ReadOnly = true, FillWeight = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });

            _dgCart.CellValueChanged += CartCellChanged;
            _dgCart.CurrentCellDirtyStateChanged += (s, e) => { if (_dgCart.IsCurrentCellDirty) _dgCart.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            _dgCart.DataError += (s, e) => { e.ThrowException = false; };

            right.Controls.Add(_dgCart);
            right.Controls.Add(footer);
            right.Controls.Add(lblCart);

            Controls.Add(left);
            Controls.Add(right);

            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.F12) Checkout(); };
        }

        private Label MakeTotal(string caption, Point loc, bool bold = false) => new Label
        {
            Location = loc,
            AutoSize = false,
            Width = 410,
            Height = bold ? 30 : 22,
            Font = new Font("Segoe UI", bold ? 16 : 10, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = bold ? Theme.TextMain : Theme.TextMuted,
            Text = caption + ": $0.00",
            TextAlign = ContentAlignment.MiddleRight
        };

        private void LoadCategories()
        {
            try
            {
                _cboCategory.Items.Clear();
                _cboCategory.Items.Add(new Category { CategoryId = 0, Name = "(All)" });
                foreach (var c in _catalog.GetCategories()) _cboCategory.Items.Add(c);
                _cboCategory.SelectedIndex = 0;
            }
            catch { }
        }

        private void LoadCustomers()
        {
            try
            {
                _cboCustomer.Items.Clear();
                _cboCustomer.Items.Add(new Customer { CustomerId = 0, FullName = "(Walk-in)" });
                foreach (var c in _catalog.GetCustomers()) _cboCustomer.Items.Add(c);
                _cboCustomer.SelectedIndex = 0;
            }
            catch { }
        }

        private void LoadCatalog()
        {
            try
            {
                var cat = _cboCategory.SelectedItem as Category;
                int? catId = (cat == null || cat.CategoryId == 0) ? (int?)null : cat.CategoryId;
                var products = _catalog.GetProducts(true, _txtSearch.Text, catId);

                _dgProducts.DataSource = products.Select(p => new
                {
                    p.ProductId,
                    p.Sku,
                    p.Name,
                    Category = p.CategoryName,
                    Price = p.Price.ToString("C2"),
                    Stock = p.StockQty
                }).ToList();
                if (_dgProducts.Columns["ProductId"] != null) _dgProducts.Columns["ProductId"].Visible = false;
            }
            catch { }
        }

        private void AddSelectedProduct()
        {
            if (_dgProducts.CurrentRow == null) return;
            var id = (int)_dgProducts.CurrentRow.Cells["ProductId"].Value;
            var p = _catalog.GetProducts().FirstOrDefault(x => x.ProductId == id);
            if (p != null) AddToCart(p);
        }

        private void AddByBarcode()
        {
            var code = _txtBarcode.Text.Trim();
            if (code.Length == 0) return;
            var p = _catalog.FindByBarcode(code);
            if (p == null) MessageBox.Show($"No product with barcode '{code}'.", "Barcode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else AddToCart(p);
            _txtBarcode.Clear(); _txtBarcode.Focus();
        }

        private void AddToCart(Product p)
        {
            var existing = _cart.FirstOrDefault(c => c.Product.ProductId == p.ProductId);
            var desired = (existing?.Quantity ?? 0) + 1;
            if (desired > p.StockQty)
            {
                MessageBox.Show($"Only {p.StockQty} in stock.", "Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (existing != null) existing.Quantity = desired;
            else _cart.Add(new CartItem { Product = p, Quantity = 1 });
            RefreshCart();
        }

        private void RefreshCart()
        {
            _suppressCartEvent = true;

            // Remember which row was selected
            int? selectedPid = null;
            if (_dgCart.CurrentRow != null)
                selectedPid = (int)_dgCart.CurrentRow.Cells["ProductId"].Value;

            _dgCart.Rows.Clear();
            foreach (var c in _cart)
            {
                _dgCart.Rows.Add(c.Product.ProductId, c.Product.Name, c.Product.Price, c.Quantity, c.LineTotal);
            }

            // Re-select the row so the user doesn't lose their place
            if (selectedPid.HasValue)
            {
                foreach (DataGridViewRow row in _dgCart.Rows)
                {
                    if ((int)row.Cells["ProductId"].Value == selectedPid.Value)
                    {
                        row.Selected = true;
                        _dgCart.CurrentCell = row.Cells["Quantity"]; // Put cursor back in Qty
                        break;
                    }
                }
            }

            _suppressCartEvent = false;
            RecomputeTotals();
        }

        private void CartCellChanged(object s, DataGridViewCellEventArgs e)
        {
            if (_suppressCartEvent || e.RowIndex < 0 || _dgCart.Columns[e.ColumnIndex].Name != "Quantity") return;

            var pid = (int)_dgCart.Rows[e.RowIndex].Cells["ProductId"].Value;
            var item = _cart.FirstOrDefault(c => c.Product.ProductId == pid);
            if (item == null) return;

            int qty = 1;
            int.TryParse(_dgCart.Rows[e.RowIndex].Cells["Quantity"].Value?.ToString(), out qty);

            if (qty <= 0) qty = 1;
            if (qty > item.Product.StockQty)
            {
                MessageBox.Show($"Only {item.Product.StockQty} in stock.", "Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                qty = item.Product.StockQty;
            }
            item.Quantity = qty;
            RefreshCart();
        }

        private void RemoveSelected()
        {
            if (_dgCart.CurrentRow == null) return;
            var pid = (int)_dgCart.CurrentRow.Cells["ProductId"].Value;
            _cart.RemoveAll(c => c.Product.ProductId == pid);
            RefreshCart();
        }

        private void RecomputeTotals()
        {
            var sub = _cart.Sum(c => c.LineTotal);
            var disc = Math.Min(_nudDiscount.Value, sub);
            var tax = Math.Round((sub - disc) * _nudTax.Value / 100m, 2);
            var total = sub - disc + tax;
            var change = _nudPaid.Value - total;

            _lblSub.Text = $"Subtotal: {sub:C2}";
            _lblDisc.Text = $"Discount: -{disc:C2}";
            _lblTax.Text = $"Tax: {tax:C2}";
            _lblTotal.Text = $"TOTAL: {total:C2}";
            _lblChange.Text = change >= 0 ? $"Change: {change:C2}" : "Insufficient";
            _lblChange.ForeColor = change >= 0 ? Theme.Success : Theme.Danger;
        }

        private void Checkout()
        {
            if (_cart.Count == 0) { MessageBox.Show("Cart is empty.", "Checkout"); return; }
            var sub = _cart.Sum(c => c.LineTotal);
            var disc = Math.Min(_nudDiscount.Value, sub);
            var taxPct = _nudTax.Value;
            var tax = Math.Round((sub - disc) * taxPct / 100m, 2);
            var total = sub - disc + tax;

            if (_nudPaid.Value < total) { MessageBox.Show("Amount paid is less than total.", "Checkout", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            try
            {
                var cust = _cboCustomer.SelectedItem as Customer;
                int? cid = (cust == null || cust.CustomerId == 0) ? (int?)null : cust.CustomerId;
                var orderId = _orders.CreateOrder(cid, (string)_cboPayment.SelectedItem, disc, taxPct, _nudPaid.Value, _cart);

                var receipt = new Receipt
                {
                    OrderId = orderId,
                    OrderNumber = $"ORD-{DateTime.Now:yyyyMMdd}-{orderId:000000}",
                    OrderDate = DateTime.Now,
                    Cashier = Session.CurrentUser.FullName,
                    Customer = cust?.FullName ?? "(Walk-in)",
                    PaymentMethod = (string)_cboPayment.SelectedItem,
                    Subtotal = sub,
                    Tax = tax,
                    Discount = disc,
                    Total = total,
                    AmountPaid = _nudPaid.Value,
                    ChangeDue = _nudPaid.Value - total
                };
                foreach (var c in _cart)
                    receipt.Lines.Add(new ReceiptLine { ProductName = c.Product.Name, Quantity = c.Quantity, UnitPrice = c.Product.Price, LineTotal = c.LineTotal });

                ShowReceipt(receipt);

                _cart.Clear();
                _nudDiscount.Value = 0; _nudTax.Value = 0; _nudPaid.Value = 0;
                RefreshCart(); LoadCatalog();
            }
            catch (SqlException ex) { MessageBox.Show(ex.Errors.Count > 0 ? ex.Errors[0].Message : ex.Message, "Checkout failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Checkout failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowReceipt(Receipt r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("==============================================");
            sb.AppendLine("              ENTERPRISE POS");
            sb.AppendLine("==============================================");
            sb.AppendLine($"Order#    : {r.OrderNumber}");
            sb.AppendLine($"Date      : {r.OrderDate:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Cashier   : {r.Cashier}");
            sb.AppendLine($"Customer  : {r.Customer}");
            sb.AppendLine("----------------------------------------------");
            foreach (var l in r.Lines)
                sb.AppendLine($"{l.Quantity,3} x {l.ProductName,-22} {l.LineTotal,10:C2}");
            sb.AppendLine("----------------------------------------------");
            sb.AppendLine($"{"Subtotal",-30} {r.Subtotal,10:C2}");
            sb.AppendLine($"{"Discount",-30} {-r.Discount,10:C2}");
            sb.AppendLine($"{"Tax",-30} {r.Tax,10:C2}");
            sb.AppendLine($"{"TOTAL",-30} {r.Total,10:C2}");
            sb.AppendLine($"{"Paid",-30} {r.AmountPaid,10:C2}");
            sb.AppendLine($"{"Change",-30} {r.ChangeDue,10:C2}");
            sb.AppendLine("==============================================");
            sb.Append("           Thank you for your business!");

            using (var f = new Form { Text = "Receipt", ClientSize = new Size(460, 520), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White })
            {
                var txt = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, Font = new Font("Consolas", 10), ScrollBars = ScrollBars.Vertical, Text = sb.ToString(), BorderStyle = BorderStyle.None };
                var btn = new Button { Text = "Save Receipt...", Dock = DockStyle.Bottom, Height = 40 };
                Theme.StyleButton(btn, Theme.Primary);
                btn.Click += (s, e) => { using (var sfd = new SaveFileDialog { Filter = "Text|*.txt", FileName = $"Receipt_{r.OrderId}.txt" }) if (sfd.ShowDialog() == DialogResult.OK) System.IO.File.WriteAllText(sfd.FileName, txt.Text); };
                f.Controls.Add(txt); f.Controls.Add(btn); f.ShowDialog(this);
            }
        }
    }
}