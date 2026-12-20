using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Game.Core.Game;
using Game.Core.Models;

namespace Game.WPF
{
    public class OrbRenderer
    {
        private readonly Canvas _canvas;
        private readonly Dictionary<Guid, Ellipse> _orbVisuals = new Dictionary<Guid, Ellipse>();
        private readonly Ellipse _boundaryCircle;
        private readonly Brush _sunBrush;
        private readonly Brush _playerBrush;
        private readonly Brush _smallerEnemyBrush;
        private readonly Brush _largerEnemyBrush;

        public OrbRenderer(Canvas canvas)
        {
            _canvas = canvas;

            _sunBrush = CreateRadialBrush(
                Color.FromRgb(178, 120, 255),
                Color.FromRgb(255, 165, 38),
                Color.FromRgb(255, 85, 0));

            _playerBrush = CreateRadialBrush(
                Color.FromRgb(215, 245, 255),
                Color.FromRgb(64, 175, 255),
                Color.FromRgb(18, 92, 196));

            _smallerEnemyBrush = CreateRadialBrush(
                Color.FromRgb(225, 190, 255),
                Color.FromRgb(152, 86, 232),
                Color.FromRgb(86, 36, 158));

            _largerEnemyBrush = CreateRadialBrush(
                Color.FromRgb(255, 195, 175),
                Color.FromRgb(235, 68, 68),
                Color.FromRgb(145, 22, 22));

            _boundaryCircle = new Ellipse
            {
                Stroke = new SolidColorBrush(Color.FromArgb(145, 110, 160, 255)),
                StrokeThickness = 2.0,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            };

            _canvas.Children.Add(_boundaryCircle);
        }

        public void Render(GameWorld world, Camera2D camera)
        {
            RenderBoundary(world.UniverseRadius, camera);

            HashSet<Guid> activeIds = new HashSet<Guid>();
            double playerRadius = world.Player.IsAlive ? world.Player.Radius : 0.0;

            foreach (Orb orb in world.Orbs)
            {
                if (!orb.IsAlive)
                {
                    continue;
                }

                activeIds.Add(orb.Id);
                if (!_orbVisuals.TryGetValue(orb.Id, out Ellipse? ellipse))
                {
                    ellipse = new Ellipse
                    {
                        IsHitTestVisible = false
                    };
                    _orbVisuals[orb.Id] = ellipse;
                    _canvas.Children.Add(ellipse);
                }

                UpdateOrbVisual(ellipse, orb, playerRadius, camera);
            }

            List<Guid> toRemove = new List<Guid>();
            foreach (KeyValuePair<Guid, Ellipse> pair in _orbVisuals)
            {
                if (!activeIds.Contains(pair.Key))
                {
                    _canvas.Children.Remove(pair.Value);
                    toRemove.Add(pair.Key);
                }
            }

            foreach (Guid id in toRemove)
            {
                _orbVisuals.Remove(id);
            }
        }

        private void RenderBoundary(double universeRadius, Camera2D camera)
        {
            Point centerScreen = camera.WorldToScreen(Vector2D.Zero);
            double radiusScreen = Math.Max(1.0, camera.ScaleLength(universeRadius));
            double diameter = radiusScreen * 2.0;

            _boundaryCircle.Width = diameter;
            _boundaryCircle.Height = diameter;
            Canvas.SetLeft(_boundaryCircle, centerScreen.X - radiusScreen);
            Canvas.SetTop(_boundaryCircle, centerScreen.Y - radiusScreen);
        }

        private void UpdateOrbVisual(Ellipse ellipse, Orb orb, double playerRadius, Camera2D camera)
        {
            Point screenCenter = camera.WorldToScreen(orb.Position);
            double screenRadius = Math.Max(1.5, camera.ScaleLength(orb.Radius));
            double diameter = screenRadius * 2.0;

            ellipse.Width = diameter;
            ellipse.Height = diameter;
            ellipse.Fill = SelectBrush(orb, playerRadius);

            if (orb.Type == OrbType.Player)
            {
                ellipse.Stroke = Brushes.White;
                ellipse.StrokeThickness = 1.5;
            }
            else
            {
                ellipse.Stroke = null;
                ellipse.StrokeThickness = 0.0;
            }

            Canvas.SetLeft(ellipse, screenCenter.X - screenRadius);
            Canvas.SetTop(ellipse, screenCenter.Y - screenRadius);
        }

        private Brush SelectBrush(Orb orb, double playerRadius)
        {
            if (orb.Type == OrbType.Sun)
            {
                return _sunBrush;
            }

            if (orb.Type == OrbType.Player)
            {
                return _playerBrush;
            }

            if (orb is EnemyOrb enemy)
            {
                return enemy.GetDangerRelation(playerRadius) == OrbRelation.Smaller
                    ? _smallerEnemyBrush
                    : _largerEnemyBrush;
            }

            return _smallerEnemyBrush;
        }

        private static RadialGradientBrush CreateRadialBrush(Color inner, Color middle, Color outer)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.4, 0.35),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            brush.GradientStops.Add(new GradientStop(inner, 0.0));
            brush.GradientStops.Add(new GradientStop(middle, 0.65));
            brush.GradientStops.Add(new GradientStop(outer, 1.0));
            brush.Freeze();
            return brush;
        }
    }
}
