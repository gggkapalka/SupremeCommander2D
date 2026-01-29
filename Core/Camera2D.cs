using System;
using System.Windows;
using System.Windows.Media;

namespace SupremeCommander2D.Core
{
    public sealed class Camera2D
    {
        public Point Position;
        public double Zoom = 1.0;

        public double MinZoom = 0.03;
        public double MaxZoom = 6.0;

        public Matrix GetViewMatrix(double viewportW, double viewportH)
        {
            var m = Matrix.Identity;
            m.Translate(-Position.X, -Position.Y);
            m.Scale(Zoom, Zoom);
            m.Translate(viewportW * 0.5, viewportH * 0.5);
            return m;
        }

        public Point ScreenToWorld(Point screen, double viewportW, double viewportH)
        {
            var view = GetViewMatrix(viewportW, viewportH);
            view.Invert();
            return view.Transform(screen);
        }

        public void ZoomAt(double zoomDelta, Point screenAnchor, double viewportW, double viewportH)
        {
            var before = ScreenToWorld(screenAnchor, viewportW, viewportH);

            Zoom *= zoomDelta;
            Zoom = Math.Max(MinZoom, Math.Min(MaxZoom, Zoom));

            var after = ScreenToWorld(screenAnchor, viewportW, viewportH);
            var diff = before - after;

            Position = new Point(Position.X + diff.X, Position.Y + diff.Y);
        }

        public void FitWorld(Rect worldRect, double viewportW, double viewportH, double padding = 0.92)
        {
            if (worldRect.Width <= 1 || worldRect.Height <= 1) return;

            var zx = viewportW / worldRect.Width;
            var zy = viewportH / worldRect.Height;

            Zoom = Math.Max(MinZoom, Math.Min(MaxZoom, Math.Min(zx, zy) * padding));
            Position = new Point(worldRect.X + worldRect.Width * 0.5,
                                 worldRect.Y + worldRect.Height * 0.5);
        }

        public void ClampToWorld(Rect worldRect, double viewportW, double viewportH)
        {
            if (viewportW <= 1 || viewportH <= 1) return;

            var halfW = viewportW / (2.0 * Zoom);
            var halfH = viewportH / (2.0 * Zoom);

            var minX = worldRect.Left + halfW;
            var maxX = worldRect.Right - halfW;
            var minY = worldRect.Top + halfH;
            var maxY = worldRect.Bottom - halfH;

            double px = Position.X;
            double py = Position.Y;

            if (minX > maxX) px = worldRect.Left + worldRect.Width * 0.5;
            else px = Math.Max(minX, Math.Min(maxX, px));

            if (minY > maxY) py = worldRect.Top + worldRect.Height * 0.5;
            else py = Math.Max(minY, Math.Min(maxY, py));

            Position = new Point(px, py);
        }
    }
}
