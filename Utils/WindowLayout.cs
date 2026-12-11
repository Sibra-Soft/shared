using System.Globalization;

namespace Shared.Utils
{
    internal static class WindowLayout
    {
        private const string Section = "mainWindow";

        public static void Restore(Form window, string path)
        {
            Ini ini;

            try { 
                ini = Ini.Load(path); 
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }

            if (!ReadInt(ini, "x", out int x) || !ReadInt(ini, "y", out int y) || !ReadInt(ini, "width", out int width) || !ReadInt(ini, "height", out int height) || width <= 0 || height <= 0) return;

            var saved = new Rectangle(x, y, width, height);
            
            window.StartPosition = FormStartPosition.Manual;
            window.Bounds = VisibleBounds(saved, window.MinimumSize, Screen.AllScreens.Select(screen => screen.WorkingArea), Screen.PrimaryScreen.WorkingArea);

            if (ini.Get(Section, "maximized") == "1")
            {
                window.WindowState = FormWindowState.Maximized;
            }
        }

        public static void Save(Form window, FormWindowState lastVisibleState, string path)
        {
            Rectangle bounds = window.WindowState == FormWindowState.Normal ? window.Bounds : window.RestoreBounds;

            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            var ini = new Ini();
            
            ini.Set(Section, "x", bounds.X.ToString(CultureInfo.InvariantCulture));
            ini.Set(Section, "y", bounds.Y.ToString(CultureInfo.InvariantCulture));
            ini.Set(Section, "width", bounds.Width.ToString(CultureInfo.InvariantCulture));
            ini.Set(Section, "height", bounds.Height.ToString(CultureInfo.InvariantCulture));
            ini.Set(Section, "maximized", lastVisibleState == FormWindowState.Maximized ? "1" : "0");
            
            try { 
                ini.Save(path); 
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static Rectangle VisibleBounds(Rectangle saved, Size minimum, IEnumerable<Rectangle> workingAreas, Rectangle primary)
        {
            foreach (Rectangle area in workingAreas)
            {
                if (area.Contains(saved.Location) && (long)saved.X + 100 <= area.Right &&
                    (long)saved.Y + 30 <= area.Bottom && saved.Width <= area.Width && saved.Height <= area.Height)
                    return saved;
            }

            int width = Math.Max(minimum.Width, Math.Min(saved.Width, primary.Width));
            int height = Math.Max(minimum.Height, Math.Min(saved.Height, primary.Height));

            return new Rectangle(primary.Left + Math.Max(0, (primary.Width - width) / 2), primary.Top + Math.Max(0, (primary.Height - height) / 2), width, height);
        }

        private static bool ReadInt(Ini ini, string key, out int value)
        {
            return int.TryParse(ini.Get(Section, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
