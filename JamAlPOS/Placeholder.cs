using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JamAlPOS
{
    /// <summary>
    /// .NET Framework has no TextBox.PlaceholderText. This uses the Win32
    /// EM_SETCUEBANNER message to render placeholder text.
    /// </summary>
    internal static class Placeholder
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void Apply(TextBox txt, string text)
        {
            if (txt == null || string.IsNullOrEmpty(text)) return;
            if (txt.IsHandleCreated)
                SendMessage(txt.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
            else
                txt.HandleCreated += (s, e) => SendMessage(txt.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
        }
    }
}