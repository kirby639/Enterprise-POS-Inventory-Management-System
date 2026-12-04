using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class UsersForm : Form
    {
        private readonly UserService _svc = new UserService();
        private DataGridView _grid;

        public UsersForm()
        {
            Text = "Users & Roles"; WindowState = FormWindowState.Maximized; BackColor = Theme.LightBg; Font = Theme.FontNormal;

            var top = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(20, 10, 20, 10) };
            var btnAdd = new Button { Text = "+ Add User", Location = new Point(0, 8), Size = new Size(120, 32) };
            Theme.StyleButton(btnAdd, Theme.Success);
            btnAdd.Click += (s, e) => AddUser();

            var btnToggle = new Button { Text = "Toggle Active", Location = new Point(130, 8), Size = new Size(120, 32) };
            Theme.StyleButton(btnToggle, Theme.Danger);
            btnToggle.Click += (s, e) => ToggleActive();

            var btnPwd = new Button { Text = "Reset Password", Location = new Point(260, 8), Size = new Size(130, 32) };
            Theme.StyleButton(btnPwd, Theme.Primary);
            btnPwd.Click += (s, e) => ResetPassword();

            var btnRef = new Button { Text = "Refresh", Location = new Point(400, 8), Size = new Size(90, 32) };
            Theme.StyleButton(btnRef, Color.Gray);
            btnRef.Click += (s, e) => LoadGrid();

            top.Controls.AddRange(new Control[] { btnAdd, btnToggle, btnPwd, btnRef });

            _grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(_grid);

            Controls.Add(_grid); Controls.Add(top); LoadGrid();
        }

        private void LoadGrid()
        {
            try
            {
                _grid.DataSource = _svc.GetAll().Select(u => new { u.UserId, u.Username, u.FullName, Role = u.RoleName, u.IsActive }).ToList();
                if (_grid.Columns["UserId"] != null) _grid.Columns["UserId"].Visible = false;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Users"); }
        }

        private int? SelectedId()
        {
            if (_grid.CurrentRow == null) return null;
            return (int)_grid.CurrentRow.Cells["UserId"].Value;
        }

        private void ToggleActive()
        {
            var id = SelectedId(); if (id == null) return;
            var active = (bool)_grid.CurrentRow.Cells["IsActive"].Value;
            if (id.Value == Session.CurrentUser.UserId && active) { MessageBox.Show("You cannot deactivate your own account.", "Users"); return; }
            try { _svc.SetActive(id.Value, !active); LoadGrid(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Users"); }
        }

        private void ResetPassword()
        {
            var id = SelectedId(); if (id == null) return;
            using (var dlg = new TextPrompt("New Password"))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { _svc.ChangePassword(id.Value, dlg.Value); MessageBox.Show("Password updated.", "Users"); } catch (Exception ex) { MessageBox.Show(ex.Message, "Users"); }
            }
        }

        private void AddUser()
        {
            using (var dlg = new NewUserDialog(_svc.GetRoles()))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { _svc.Create(dlg.Username, dlg.Password, dlg.FullName, dlg.RoleId); LoadGrid(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Add user"); }
            }
        }

        private class TextPrompt : Form
        {
            public string Value { get; private set; }
            public TextPrompt(string caption)
            {
                Text = caption; Width = 360; Height = 160; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Theme.LightBg;
                var t = new TextBox { Location = new Point(15, 20), Width = 320, UseSystemPasswordChar = true };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(165, 60), Size = new Size(80, 30) };
                Theme.StyleButton(ok, Theme.Primary);
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(255, 60), Size = new Size(80, 30) };
                Theme.StyleButton(cancel, Color.Gray);
                ok.Click += (s, e) => Value = t.Text;
                Controls.AddRange(new Control[] { t, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
            }
        }

        private class NewUserDialog : Form
        {
            public string Username { get; private set; }
            public string Password { get; private set; }
            public string FullName { get; private set; }
            public int RoleId { get; private set; }

            public NewUserDialog(List<KeyValuePair<int, string>> roles)
            {
                Text = "New User"; ClientSize = new Size(380, 260); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Theme.LightBg;

                Controls.Add(new Label { Text = "Username", Location = new Point(15, 20), AutoSize = true });
                var tU = new TextBox { Location = new Point(120, 18), Width = 240 };
                Controls.Add(new Label { Text = "Full Name", Location = new Point(15, 55), AutoSize = true });
                var tN = new TextBox { Location = new Point(120, 53), Width = 240 };
                Controls.Add(new Label { Text = "Password", Location = new Point(15, 90), AutoSize = true });
                var tP = new TextBox { Location = new Point(120, 88), Width = 240, UseSystemPasswordChar = true };
                Controls.Add(new Label { Text = "Role", Location = new Point(15, 125), AutoSize = true });

                var cR = new ComboBox { Location = new Point(120, 123), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var r in roles) cR.Items.Add(r);
                cR.DisplayMember = "Value"; cR.ValueMember = "Key";
                if (cR.Items.Count > 0) cR.SelectedIndex = 0;

                var ok = new Button { Text = "Create", DialogResult = DialogResult.OK, Location = new Point(200, 190), Size = new Size(80, 30) };
                Theme.StyleButton(ok, Theme.Success);
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(290, 190), Size = new Size(80, 30) };
                Theme.StyleButton(cancel, Color.Gray);

                ok.Click += (s, e) => {
                    if (string.IsNullOrWhiteSpace(tU.Text) || string.IsNullOrWhiteSpace(tN.Text) || tP.Text.Length < 6 || cR.SelectedItem == null) { MessageBox.Show("All fields required; password must be at least 6 characters."); DialogResult = DialogResult.None; return; }
                    Username = tU.Text.Trim(); FullName = tN.Text.Trim(); Password = tP.Text; RoleId = ((KeyValuePair<int, string>)cR.SelectedItem).Key;
                };
                Controls.AddRange(new Control[] { tU, tN, tP, cR, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
            }
        }
    }
}