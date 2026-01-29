using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SupremeCommander2D.UI
{
    public static class HelpOverlayRenderer
    {
        public static void Draw(DrawingContext dc)
        {
            var dpi = VisualTreeHelper.GetDpi(Application.Current.MainWindow);
            double px = dpi.PixelsPerDip;

            string text =
                "CONTROLS\n" +
                "WASD - camera\n" +
                "MouseWheel - zoom\n" +
                "MMB drag - pan\n" +
                "LMB drag - select\n" +
                "RMB - move/attack/reclaim\n" +
                "Q+RMB - attack-move\n" +
                "Z/X/C/V/B/N/M - build\n" +
                "U - factory upgrade\n" +
                "P - pause\n" +
                "O - speed\n" +
                "ENTER - restart after end\n" +
                "ESC - exit to menu after end\n" +
                "F10 - toggle this help";

            var ft = new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                16,
                Brushes.White,
                px);

            double w = ft.Width + 40;
            double h = ft.Height + 34;

            var bg = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0));
            dc.DrawRoundedRectangle(bg, null, new Rect(18, 18, w, h), 12, 12);
            dc.DrawText(ft, new Point(38, 35));
        }
    }
}
