using Microsoft.Win32;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RdpToolbox.Services
{
    // Light and dark colouring for the WinForms UI. WinForms on .NET Framework has no dark mode
    // of its own, so dark is applied control by control: explicit colours where WinForms honours
    // them, flat styles where the themed renderers would otherwise draw light chrome, and the
    // system's dark window themes for inputs and the title bar.
    internal static class ThemeService
    {
        public static readonly Color DarkBack = Color.FromArgb(32, 32, 32);
        public static readonly Color DarkSurface = Color.FromArgb(45, 45, 45);
        public static readonly Color DarkSurfaceHover = Color.FromArgb(60, 60, 60);
        public static readonly Color DarkSurfacePressed = Color.FromArgb(75, 75, 75);
        public static readonly Color DarkBorder = Color.FromArgb(85, 85, 85);
        public static readonly Color DarkText = Color.FromArgb(240, 240, 240);

        // Windows 10 20H1 and later; earlier builds used 19 for the same attribute.
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY = 19;

        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_FRAMECHANGED = 0x0020;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

        // "system" | "light" | "dark"
        public static bool IsDark(string setting)
        {
            if (setting == "dark") return true;
            if (setting == "light") return false;
            return SystemUsesDarkApps();
        }

        private static bool SystemUsesDarkApps()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void Apply(Control root, bool dark)
        {
            var form = root as Form;
            if (form != null)
                ApplyTitleBar(form, dark);

            ApplyTo(root, dark);
        }

        private static void ApplyTitleBar(Form form, bool dark)
        {
            int value = dark ? 1 : 0;
            if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY, ref value, sizeof(int));

            // The frame only repaints with the new colour once it is told it changed.
            SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);
        }

        private static void PaintDarkGroupBox(object sender, PaintEventArgs e)
        {
            var box = (GroupBox)sender;
            var textSize = TextRenderer.MeasureText(e.Graphics, box.Text, box.Font);
            int lineY = textSize.Height / 2;

            e.Graphics.Clear(box.BackColor);
            using (var pen = new Pen(DarkBorder))
                e.Graphics.DrawRectangle(pen, 0, lineY, box.Width - 1, box.Height - lineY - 1);

            var textBounds = new Rectangle(6, 0, textSize.Width, textSize.Height);
            using (var brush = new SolidBrush(box.BackColor))
                e.Graphics.FillRectangle(brush, textBounds);
            TextRenderer.DrawText(e.Graphics, box.Text, box.Font, textBounds.Location, box.ForeColor);
        }

        private static void ApplyTo(Control control, bool dark)
        {
            // Colours are ambient: labels, panels and group boxes take them from the form, so they
            // need nothing of their own.
            if (control is Form)
            {
                if (dark)
                {
                    control.BackColor = DarkBack;
                    control.ForeColor = DarkText;
                }
                else
                {
                    control.ResetBackColor();
                    control.ResetForeColor();
                }
            }
            else if (control is Button)
            {
                var button = (Button)control;
                if (dark)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.BackColor = DarkSurface;
                    button.ForeColor = DarkText;
                    button.FlatAppearance.BorderColor = DarkBorder;
                    button.FlatAppearance.MouseOverBackColor = DarkSurfaceHover;
                    button.FlatAppearance.MouseDownBackColor = DarkSurfacePressed;
                }
                else
                {
                    button.FlatStyle = FlatStyle.Standard;
                    button.ResetBackColor();
                    button.ResetForeColor();
                    button.UseVisualStyleBackColor = true;
                }
            }
            else if (control is GroupBox)
            {
                // The themed group box draws its caption in a fixed dark colour whatever ForeColor
                // says, so in dark mode it is painted over entirely.
                control.Paint -= PaintDarkGroupBox;
                if (dark)
                    control.Paint += PaintDarkGroupBox;
                control.Invalidate();
            }
            else if (control is CheckBox)
            {
                // The themed check box glyph is always drawn light; the flat one follows the colours.
                var check = (CheckBox)control;
                check.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                if (dark)
                    check.FlatAppearance.BorderColor = DarkBorder;
            }
            else if (control is ComboBox || control is TextBox)
            {
                if (dark)
                {
                    control.BackColor = DarkSurface;
                    control.ForeColor = DarkText;
                }
                else
                {
                    control.ResetBackColor();
                    control.ResetForeColor();
                }

                // The system's dark control theme draws the combo box arrow and the scroll bars;
                // null restores the default theme.
                SetWindowTheme(control.Handle, dark ? "DarkMode_CFD" : null, null);
            }

            foreach (Control child in control.Controls)
                ApplyTo(child, dark);
        }
    }
}
