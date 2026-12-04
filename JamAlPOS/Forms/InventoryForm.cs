using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Data.SqlClient;
using JamAlPOS.Models;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class InventoryForm : Form
    {
        private readonly CatalogService _catalog = new CatalogService();
        private readonly InventoryService _inv = new InventoryService();
        private DataGridView _grid;
        private ComboBox _cboProduct;
        private NumericUpDown _nudQty;
        private TextBox _txtReason;

        public InventoryForm()
        {
            Text = "Inventory";
            WindowState = FormWindowState.Maximized;
            BackColor = Theme.LightBg;
            Font = Theme.FontNormal;

            // --- TOP BAR (Inputs) ---
            var top = new Panel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(20, 15, 20, 15), BackColor = Color.White };

            var lblProd = new Label { Text = "Product", Location = new Point(20, 18), AutoSize = true, Font = Theme.FontBold, ForeColor = Theme.TextMain };
            _cboProduct = new ComboBox { Location = new Point(85, 15), Width = 320, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", Font = Theme.FontNormal };

            var lblQty = new Label { Text = "Change Qty", Location = new Point(425, 18), AutoSize = true, Font = Theme.FontBold, ForeColor = Theme.TextMain };
            _nudQty = new NumericUpDown { Location = new Point(515, 15), Width = 100, DecimalPlaces = 0, Minimum = -1000000, Maximum = 1000000, Value = 0, Font = Theme.FontNormal };

            var lblReason = new Label { Text = "Reason", Location = new Point(635, 18), AutoSize = true, Font = Theme.FontBold, ForeColor = Theme.TextMain };
            _txtReason = new TextBox { Location = new Point(695, 15), Width = 300, Font = Theme.FontNormal };
            Placeholder.Apply(_txtReason, "Restock / damage / audit...");

            var btn = new Button { Text = "Apply Adjustment", Location = new Point(20, 50), Size = new Size(180, 32) };
            Theme.StyleButton(btn, Theme.Primary);
            btn.Click += (s, e) => Apply();

            // IMPORTANT: Add ALL controls to the top panel
            top.Controls.AddRange(new Control[] { lblProd, _cboProduct, lblQty, _nudQty, lblReason, _txtReason, btn });

            // --- BOTTOM GRID (Data) ---
            _grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(_grid);
            _grid.SelectionChanged += (s, e) => {
                if (_grid.CurrentRow == null) return;
                var id = (int)_grid.CurrentRow.Cells["ProductId"].Value;
                for (int i = 0; i < _cboProduct.Items.Count; i++)
                    if (((Product)_cboProduct.Items[i]).ProductId == id) { _cboProduct.SelectedIndex = i; break; }
            };

            Controls.Add(_grid);
            Controls.Add(top);

            LoadProducts();
            LoadGrid();
        }

        private void LoadProducts()
        {
            try
            {
                _cboProduct.Items.Clear();
                foreach (var p in _catalog.GetProducts(activeOnly: true)) _cboProduct.Items.Add(p);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error loading products"); }
        }

        private void LoadGrid()
        {
            try
            {
                _grid.DataSource = _catalog.GetProducts(activeOnly: false)
                    .Select(p => new {
                        p.ProductId,
                        p.Sku,
                        p.Name,
                        Category = p.CategoryName,
                        Stock = p.StockQty,
                        Reorder = p.ReorderLevel
                    }).ToList();
                if (_grid.Columns["ProductId"] != null) _grid.Columns["ProductId"].Visible = false;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error loading grid"); }
        }

        private void Apply()
        {
            var p = _cboProduct.SelectedItem as Product;
            if (p == null) { MessageBox.Show("Please select a product from the dropdown.", "Missing Info"); return; }
            if (_nudQty.Value == 0) { MessageBox.Show("Quantity change must not be 0.", "Missing Info"); return; }
            if (string.IsNullOrWhiteSpace(_txtReason.Text)) { MessageBox.Show("You must provide a reason for the adjustment.", "Missing Info"); return; }

            try
            {
                var newStock = _inv.Adjust(p.ProductId, (int)_nudQty.Value, _txtReason.Text.Trim(), Session.CurrentUser.UserId);
                MessageBox.Show($"Success! New stock for '{p.Name}': {newStock}", "Adjustment Applied", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _nudQty.Value = 0;
                _txtReason.Clear();
                LoadProducts();
                LoadGrid();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(ex.Errors.Count > 0 ? ex.Errors[0].Message : ex.Message, "Adjustment failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}