using System.Windows;
using Game.Core.Models;

namespace Game.WPF
{
    public class Camera2D
    {
        private double _zoom = 0.42;

        public Vector2D Center { get; set; } = Vector2D.Zero;
        public double MinZoom { get; }
        public double MaxZoom { get; }
        public double ViewportWidth { get; set; } = 1000.0;
        public double ViewportHeight { get; set; } = 720.0;
        public double Zoom
        {
            get => _zoom;
            set => _zoom = Math.Clamp(value, MinZoom, MaxZoom);
        }

        public Camera2D(double initialZoom = 0.42, double minZoom = 0.15, double maxZoom = 4.0)
        {
            MinZoom = minZoom;
            MaxZoom = maxZoom;
            Zoom = initialZoom;
        }

        public void ZoomBy(int wheelDelta)
        {
            if (wheelDelta == 0)
            {
                return;
            }

            double steps = wheelDelta / 120.0;
            double factor = Math.Pow(1.12, steps);
            Zoom *= factor;
        }

        public void FitUniverse(double universeRadius)
        {
            if (universeRadius <= 0.0 || ViewportWidth <= 0.0 || ViewportHeight <= 0.0)
            {
                return;
            }

            double minDimension = Math.Min(ViewportWidth, ViewportHeight);
            Zoom = (minDimension * 0.44) / universeRadius;
        }

        public Point WorldToScreen(Vector2D worldPos)
        {
            double screenX = ((worldPos.X - Center.X) * Zoom) + (ViewportWidth * 0.5);
            double screenY = ((worldPos.Y - Center.Y) * Zoom) + (ViewportHeight * 0.5);
            return new Point(screenX, screenY);
        }

        public Vector2D ScreenToWorld(Point screenPos)
        {
            double worldX = ((screenPos.X - (ViewportWidth * 0.5)) / Zoom) + Center.X;
            double worldY = ((screenPos.Y - (ViewportHeight * 0.5)) / Zoom) + Center.Y;
            return new Vector2D(worldX, worldY);
        }

        public double ScaleLength(double worldLength)
        {
            return worldLength * Zoom;
        }
    }
}
