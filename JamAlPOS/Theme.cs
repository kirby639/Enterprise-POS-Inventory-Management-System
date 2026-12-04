using System.Drawing;
using System.Windows.Forms;

namespace JamAlPOS
{
    public static class Theme
    {
        public static readonly Color Primary = Color.FromArgb(79, 70, 229);   // Indigo
        public static readonly Color Success = Color.FromArgb(22, 163, 74);   // Green
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);    // Red
        public static readonly Color DarkBg = Color.FromArgb(15, 23, 42);     // Slate Dark
        public static readonly Color LightBg = Color.FromArgb(243, 244, 246); // Light Gray
        public static readonly Color TextMain = Color.FromArgb(31, 41, 55);   // Dark Gray
        public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);

        public static readonly Font FontH1 = new Font("Segoe UI", 20, FontStyle.Bold);
        public static readonly Font FontH2 = new Font("Segoe UI", 14, FontStyle.Bold);
        public static readonly Font FontNormal = new Font("Segoe UI", 10, FontStyle.Regular);
        public static readonly Font FontBold = new Font("Segoe UI", 10, FontStyle.Bold);

        public static void StyleButton(Button btn, Color bgColor)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = bgColor;
            btn.ForeColor = Color.White;
            btn.Font = FontBold;
            btn.Cursor = Cursors.Hand;
        }

        public static void StyleGrid(DataGridView dgv)
        {
            dgv.BorderStyle = BorderStyle.None;
            dgv.BackgroundColor = Color.White;
            dgv.EnableHeadersVisualStyles = false;
            dgv.RowHeadersVisible = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.MultiSelect = false;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Color.FromArgb(229, 231, 235);

            dgv.ColumnHeadersDefaultCellStyle.BackColor = LightBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = TextMuted;
            dgv.ColumnHeadersDefaultCellStyle.Font = FontBold;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 10, 10, 10);
            dgv.ColumnHeadersHeight = 45;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

            dgv.DefaultCellStyle.BackColor = Color.White;
            dgv.DefaultCellStyle.ForeColor = TextMain;
            dgv.DefaultCellStyle.Font = FontNormal;
            dgv.DefaultCellStyle.Padding = new Padding(10, 5, 10, 5);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 231, 255);
            dgv.DefaultCellStyle.SelectionForeColor = TextMain;
            dgv.RowTemplate.Height = 40;
        }
    }
}