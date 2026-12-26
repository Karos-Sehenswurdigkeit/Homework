using System.Numerics;
using System.Windows;

namespace Osmos.App
{
    public class Viewport
    {
        private const float MinZoom = 0.15f;
        private const float MaxZoom = 4.5f;
        private float _zoom = 0.42f;
        private float _targetZoom = 0.42f;

        public Vector2 CameraPositionXY { get; set; } = Vector2.Zero;
        public float ViewportWidth { get; set; } = 1000f;
        public float ViewportHeight { get; set; } = 720f;
        public float Zoom
        {
            get => _zoom;
            set
            {
                _zoom = Math.Clamp(value, MinZoom, MaxZoom);
                _targetZoom = _zoom;
            }
        }

        public Vector2 ScreenToWorld(Point screenPoint)
        {
            float worldX = (((float)screenPoint.X - (ViewportWidth * 0.5f)) / Zoom) + CameraPositionXY.X;
            // World +Y goes upward, while WPF screen +Y goes downward
            float worldY = (((ViewportHeight * 0.5f) - (float)screenPoint.Y) / Zoom) + CameraPositionXY.Y;
            return new Vector2(worldX, worldY);
        }

        public Point WorldToScreen(Vector2 worldPoint)
        {
            double screenX = ((worldPoint.X - CameraPositionXY.X) * Zoom) + (ViewportWidth * 0.5);
            double screenY = (ViewportHeight * 0.5) - ((worldPoint.Y - CameraPositionXY.Y) * Zoom);
            return new Point(screenX, screenY);
        }

        public void ZoomBy(int wheelDelta)
        {
            if (wheelDelta == 0)
            {
                return;
            }

            float steps = wheelDelta / 120.0f;
            float factor = MathF.Pow(1.14f, steps);
            _targetZoom = Math.Clamp(_targetZoom * factor, MinZoom, MaxZoom);
        }

        public void PanByScreenDelta(Vector2 screenDelta)
        {
            if (Zoom <= 0f)
            {
                return;
            }

            // Moving mouse right shifts camera left in world; moving mouse down shifts camera up in world
            CameraPositionXY -= new Vector2(screenDelta.X / Zoom, -screenDelta.Y / Zoom);
        }

        public void StepSmoothZoom(float elapsedSeconds)
        {
            if (MathF.Abs(_targetZoom - _zoom) < 1e-4f)
            {
                _zoom = _targetZoom;
                return;
            }

            float blend = 1f - MathF.Exp(-14f * Math.Clamp(elapsedSeconds, 0f, 0.05f));
            _zoom += (_targetZoom - _zoom) * blend;
        }

        public void FitUniverse(float universeRadius)
        {
            if (universeRadius <= 0f || ViewportWidth <= 0f || ViewportHeight <= 0f)
            {
                return;
            }

            CameraPositionXY = Vector2.Zero;
            float minDim = MathF.Min(ViewportWidth, ViewportHeight);
            Zoom = (minDim * 0.47f) / universeRadius;
        }

        public double ScaleLength(float worldLength)
        {
            return worldLength * Zoom;
        }
    }
}
