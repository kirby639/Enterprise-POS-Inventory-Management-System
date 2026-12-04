using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Data.SqlClient;
using JamAlPOS.Models;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class ProductsForm : Form
    {
        private readonly LinqCatalogService _catalog = new LinqCatalogService();
        private DataGridView _grid;
        private TextBox _txtSearch;

        public ProductsForm()
        {
            Text = "Products"; WindowState = FormWindowState.Maximized; BackColor = Theme.LightBg; Font = Theme.FontNormal;

            var top = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(20, 10, 20, 10) };
            _txtSearch = new TextBox { Width = 250, Location = new Point(0, 10), Font = Theme.FontNormal };
            Placeholder.Apply(_txtSearch, "Search by name or SKU...");
            _txtSearch.TextChanged += (s, e) => LoadGrid();

            var btnAdd = new Button { Text = "+ Add Product", Location = new Point(270, 8), Size = new Size(120, 32) };
            Theme.StyleButton(btnAdd, Theme.Success);
            btnAdd.Click += (s, e) => EditProduct(null);

            var btnEdit = new Button { Text = "Edit", Location = new Point(400, 8), Size = new Size(90, 32) };
            Theme.StyleButton(btnEdit, Theme.Primary);
            btnEdit.Click += (s, e) => { var p = Selected(); if (p != null) EditProduct(p); };

            var btnDel = new Button { Text = "Deactivate", Location = new Point(500, 8), Size = new Size(100, 32) };
            Theme.StyleButton(btnDel, Theme.Danger);
            btnDel.Click += (s, e) => DeactivateProduct();

            var btnRefresh = new Button { Text = "Refresh", Location = new Point(610, 8), Size = new Size(90, 32) };
            Theme.StyleButton(btnRefresh, Color.Gray);
            btnRefresh.Click += (s, e) => LoadGrid();

            top.Controls.AddRange(new Control[] { _txtSearch, btnAdd, btnEdit, btnDel, btnRefresh });

            _grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(_grid);
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditProduct(Selected()); };

            Controls.Add(_grid); Controls.Add(top); LoadGrid();
        }

        private void LoadGrid()
        {
            try
            {
                var list = _catalog.GetProducts(activeOnly: false, search: _txtSearch.Text);
                _grid.DataSource = list.Select(p => new { p.ProductId, p.Sku, p.Name, Category = p.CategoryName, Price = p.Price, Cost = p.Cost, Stock = p.StockQty, Reorder = p.ReorderLevel, Active = p.IsActive }).ToList();
                if (_grid.Columns["ProductId"] != null) _grid.Columns["ProductId"].Visible = false;
                if (_grid.Columns["Price"] != null) _grid.Columns["Price"].DefaultCellStyle.Format = "C2";
                if (_grid.Columns["Cost"] != null) _grid.Columns["Cost"].DefaultCellStyle.Format = "C2";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Products"); }
        }

        private Product Selected()
        {
            if (_grid.CurrentRow == null) return null;
            var id = (int)_grid.CurrentRow.Cells["ProductId"].Value;
            return _catalog.GetProducts(activeOnly: false).FirstOrDefault(p => p.ProductId == id);
        }

        private void DeactivateProduct()
        {
            var p = Selected(); if (p == null) return;
            if (MessageBox.Show($"Deactivate '{p.Name}'?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { _catalog.DeactivateProduct(p.ProductId); LoadGrid(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Deactivate"); }
        }

        private void EditProduct(Product p)
        {
            using (var dlg = new ProductEditor(_catalog.GetCategories(), p))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (p == null) _catalog.InsertProduct(dlg.Result, Session.CurrentUser.UserId);
                    else { dlg.Result.ProductId = p.ProductId; _catalog.UpdateProduct(dlg.Result); }
                    LoadGrid();
                }
                catch (SqlException ex) { MessageBox.Show(ex.Errors.Count > 0 ? ex.Errors[0].Message : ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        private class ProductEditor : Form
        {
            public Product Result { get; private set; }

            public ProductEditor(List<Category> cats, Product src)
            {
                Text = src == null ? "New Product" : "Edit Product";
                ClientSize = new Size(420, 410); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Theme.LightBg;

                int y = 15;
                var tSku = Row("SKU", ref y, src?.Sku);
                var tBar = Row("Barcode", ref y, src?.Barcode);
                var tName = Row("Name", ref y, src?.Name);

                Controls.Add(new Label { Text = "Category", Location = new Point(15, y + 3), AutoSize = true });
                var cCat = new ComboBox { Location = new Point(120, y), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var c in cats) cCat.Items.Add(c);
                if (src != null) cCat.SelectedItem = cats.FirstOrDefault(c => c.CategoryId == src.CategoryId);
                else if (cCat.Items.Count > 0) cCat.SelectedIndex = 0;
                Controls.Add(cCat); y += 34;

                var nPrice = RowNum("Price", ref y, src?.Price ?? 0);
                var nCost = RowNum("Cost", ref y, src?.Cost ?? 0);
                var nStock = RowNum("Initial Stock", ref y, src?.StockQty ?? 0);
                if (src != null) nStock.Enabled = false;
                var nReorder = RowNum("Reorder Level", ref y, src?.ReorderLevel ?? 5);

                var chkActive = new CheckBox { Text = "Active", Location = new Point(120, y), Checked = src?.IsActive ?? true };
                Controls.Add(chkActive);

                var ok = new Button { Text = "Save", Location = new Point(230, 365), Size = new Size(80, 30), DialogResult = DialogResult.OK };
                Theme.StyleButton(ok, Theme.Success);
                var cancel = new Button { Text = "Cancel", Location = new Point(320, 365), Size = new Size(80, 30), DialogResult = DialogResult.Cancel };
                Theme.StyleButton(cancel, Color.Gray);

                ok.Click += (s, e) => {
                    if (string.IsNullOrWhiteSpace(tSku.Text) || string.IsNullOrWhiteSpace(tName.Text) || cCat.SelectedItem == null) { MessageBox.Show("SKU, Name, Category required."); DialogResult = DialogResult.None; return; }
                    Result = new Product { Sku = tSku.Text.Trim(), Barcode = string.IsNullOrWhiteSpace(tBar.Text) ? null : tBar.Text.Trim(), Name = tName.Text.Trim(), CategoryId = ((Category)cCat.SelectedItem).CategoryId, Price = nPrice.Value, Cost = nCost.Value, StockQty = (int)nStock.Value, ReorderLevel = (int)nReorder.Value, IsActive = chkActive.Checked };
                };
                Controls.AddRange(new Control[] { ok, cancel }); AcceptButton = ok; CancelButton = cancel;
            }

            private TextBox Row(string label, ref int y, string value)
            {
                Controls.Add(new Label { Text = label, Location = new Point(15, y + 3), AutoSize = true });
                var t = new TextBox { Location = new Point(120, y), Width = 280, Text = value ?? "" }; Controls.Add(t); y += 34; return t;
            }
            private NumericUpDown RowNum(string label, ref int y, decimal value)
            {
                Controls.Add(new Label { Text = label, Location = new Point(15, y + 3), AutoSize = true });
                var n = new NumericUpDown { Location = new Point(120, y), Width = 280, DecimalPlaces = 2, Maximum = 1000000, Value = value }; Controls.Add(n); y += 34; return n;
            }
        }
    }
}