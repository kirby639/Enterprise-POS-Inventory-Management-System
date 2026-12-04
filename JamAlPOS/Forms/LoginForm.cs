using System;
using System.Drawing;
using System.Windows.Forms;
using JamAlPOS.Services;

namespace JamAlPOS.Forms
{
    public class LoginForm : Form
    {
        private TextBox _txtUser, _txtPass;

        public LoginForm()
        {
            Text = "Enterprise POS — Sign In";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(400, 280);
            BackColor = Theme.LightBg;

            var card = new Panel { Bounds = new Rectangle(30, 30, 340, 220), BackColor = Color.White };
            card.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, Color.LightGray, ButtonBorderStyle.Solid);

            var title = new Label
            {
                Text = "Welcome Back",
                Font = Theme.FontH1,
                ForeColor = Theme.TextMain,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(0, 20, 340, 40)
            };

            _txtUser = new TextBox { Bounds = new Rectangle(40, 80, 260, 30), Font = Theme.FontNormal };
            _txtUser.AutoSize = false; _txtUser.Height = 30;

            _txtPass = new TextBox { Bounds = new Rectangle(40, 120, 260, 30), Font = Theme.FontNormal, UseSystemPasswordChar = true };
            _txtPass.AutoSize = false; _txtPass.Height = 30;

            var btn = new Button { Text = "Sign In", Bounds = new Rectangle(40, 170, 260, 36) };
            Theme.StyleButton(btn, Theme.Primary);
            btn.Click += DoLogin;
            AcceptButton = btn;

            card.Controls.AddRange(new Control[] { title, _txtUser, _txtPass, btn });
            Controls.Add(card);
            Shown += (s, e) => _txtUser.Focus();
        }

        private void DoLogin(object s, EventArgs e)
        {
            try
            {
                var user = new AuthService().Login(_txtUser.Text.Trim(), _txtPass.Text);
                if (user == null)
                {
                    MessageBox.Show("Invalid username or password.", "Sign In", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _txtPass.Clear(); _txtPass.Focus(); return;
                }
                Session.CurrentUser = user;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Login error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}