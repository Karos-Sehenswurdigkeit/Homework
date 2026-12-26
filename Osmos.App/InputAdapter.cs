using System.Numerics;
using System.Windows;
using Osmos.Core.Game;

namespace Osmos.App
{
    public class InputAdapter
    {
        private readonly IGameSimulation _simulation;
        private readonly Viewport _viewport;
        private Point _lastCursorScreenPoint;
        private bool _hasCursorPoint;

        public Vector2 CurrentAimDirection { get; private set; }
        public bool IsLeftMouseHeld { get; private set; }

        public InputAdapter(IGameSimulation simulation, Viewport viewport)
        {
            _simulation = simulation;
            _viewport = viewport;
        }

        public void OnMouseMove(Point screenPoint)
        {
            _lastCursorScreenPoint = screenPoint;
            _hasCursorPoint = true;
            UpdateAimDirection(screenPoint);
        }

        public void OnMouseLeftButtonDown(Point screenPoint)
        {
            _lastCursorScreenPoint = screenPoint;
            _hasCursorPoint = true;
            IsLeftMouseHeld = true;

            UpdateAimDirection(screenPoint);
            if (CurrentAimDirection.LengthSquared() > 1e-8f)
            {
                _simulation.RequestSplit(CurrentAimDirection);
            }
        }

        public void OnMouseLeftButtonUp()
        {
            IsLeftMouseHeld = false;
        }

        public void TickHoldFire()
        {
            if (!IsLeftMouseHeld || !_hasCursorPoint)
            {
                return;
            }

            UpdateAimDirection(_lastCursorScreenPoint);
            if (CurrentAimDirection.LengthSquared() > 1e-8f)
            {
                _simulation.RequestSplit(CurrentAimDirection);
            }
        }

        public void OnMouseWheel(int delta)
        {
            _viewport.ZoomBy(delta);
        }

        private void UpdateAimDirection(Point screenPoint)
        {
            Vector2 worldCursor = _viewport.ScreenToWorld(screenPoint);
            Vector2 delta = worldCursor - _simulation.Player.PositionXY;
            if (delta.LengthSquared() <= 1e-8f)
            {
                CurrentAimDirection = Vector2.Zero;
                return;
            }

            CurrentAimDirection = Vector2.Normalize(delta);
        }
    }
}
