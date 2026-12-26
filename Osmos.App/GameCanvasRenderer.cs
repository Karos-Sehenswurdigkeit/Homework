using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Osmos.App
{
    public class GameCanvasRenderer
    {
        private sealed class OrbVisual
        {
            public Viewbox Container { get; }
            public Ellipse Body { get; }
            public Canvas? SmallerFace { get; }
            public Canvas? LargerFace { get; }

            public OrbVisual(Viewbox container, Ellipse body, Canvas? smallerFace = null, Canvas? largerFace = null)
            {
                Container = container;
                Body = body;
                SmallerFace = smallerFace;
                LargerFace = largerFace;
            }
        }

        private readonly Viewport _viewport;
        private readonly Canvas _canvas;
        private readonly Dictionary<int, OrbVisual> _orbVisuals = new Dictionary<int, OrbVisual>();
        private readonly List<(Ellipse Star, double NormX, double NormY)> _stars = new List<(Ellipse, double, double)>();
        private readonly Ellipse _universeWash;
        private readonly Ellipse _nebulaBlue;
        private readonly Ellipse _nebulaViolet;
        private readonly Ellipse _boundaryRing;
        private readonly Ellipse _sunSoftGlow;
        private readonly Line _thrustLine;
        private readonly Polygon _thrustArrowHead;

        private readonly Brush _inkBrush;
        private readonly Brush _sunBodyBrush;
        private readonly Brush _sunCoronaBrush;
        private readonly Brush _sunGlowBrush;
        private readonly Brush _playerBrush;
        private readonly Brush _purpleBrush;
        private readonly Brush _redBrush;

        private readonly Geometry _sunCoronaGeometry;
        private readonly Geometry _playerSmileGeometry;
        private readonly Geometry _sunMouthGeometry;
        private readonly Geometry _scaredMouthGeometry;

        private Vector2 _aimDirection;
        private bool _showAimIndicator;

        public GameCanvasRenderer(Viewport viewport, Canvas canvas)
        {
            _viewport = viewport;
            _canvas = canvas;

            // Deep navy marker-ink color matching the hand-drawn sketch
            _inkBrush = FreezeBrush(new SolidColorBrush(Color.FromRgb(23, 37, 84)));

            _sunGlowBrush = CreateSoftHalo(Color.FromArgb(65, 255, 178, 56), Color.FromArgb(0, 255, 130, 30));
            _sunCoronaBrush = CreateOrbBrush(Color.FromRgb(253, 212, 102), Color.FromRgb(249, 128, 36));
            _sunBodyBrush = CreateOrbBrush(Color.FromRgb(254, 245, 170), Color.FromRgb(252, 176, 64));

            _playerBrush = CreateOrbBrush(Color.FromRgb(174, 228, 255), Color.FromRgb(78, 168, 250));
            _purpleBrush = CreateOrbBrush(Color.FromRgb(228, 200, 255), Color.FromRgb(172, 112, 245));
            _redBrush = CreateOrbBrush(Color.FromRgb(255, 192, 184), Color.FromRgb(239, 88, 84));

            _sunCoronaGeometry = BuildWavyCoronaGeometry(lobes: 16, innerRadius: 40.5, outerRadius: 48.8);
            _sunMouthGeometry = FreezeGeometry(Geometry.Parse("M 43,54 L 57,54 L 50,65 Z"));
            _playerSmileGeometry = FreezeGeometry(Geometry.Parse("M 44,54 L 50,62 L 56,54"));
            _scaredMouthGeometry = FreezeGeometry(Geometry.Parse("M 27,68 Q 33,61 39,68 T 51,68 T 63,68 T 74,68"));

            InitializeBackgroundStars();

            _universeWash = new Ellipse
            {
                Fill = CreateUniverseInteriorBrush(),
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_universeWash);

            _nebulaBlue = new Ellipse
            {
                Fill = CreateSoftHalo(Color.FromArgb(46, 56, 130, 246), Color.FromArgb(14, 30, 64, 175)),
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_nebulaBlue);

            _nebulaViolet = new Ellipse
            {
                Fill = CreateSoftHalo(Color.FromArgb(42, 139, 92, 246), Color.FromArgb(12, 88, 28, 135)),
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_nebulaViolet);

            _boundaryRing = new Ellipse
            {
                Stroke = FreezeBrush(new SolidColorBrush(Color.FromArgb(165, 138, 180, 248))),
                StrokeThickness = 1.8,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_boundaryRing);

            _sunSoftGlow = new Ellipse
            {
                Fill = _sunGlowBrush,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_sunSoftGlow);

            _thrustLine = new Line
            {
                Stroke = FreezeBrush(new SolidColorBrush(Color.FromArgb(235, 125, 224, 255))),
                StrokeThickness = 2.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_thrustLine);

            _thrustArrowHead = new Polygon
            {
                Fill = FreezeBrush(new SolidColorBrush(Color.FromArgb(245, 186, 240, 255))),
                Stroke = FreezeBrush(new SolidColorBrush(Color.FromArgb(220, 30, 58, 138))),
                StrokeThickness = 1.0,
                StrokeLineJoin = PenLineJoin.Round,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_thrustArrowHead);
        }

        public void SetAimIndicator(Vector2 aimDirection, bool visible)
        {
            _aimDirection = aimDirection;
            _showAimIndicator = visible;
        }

        public void Render(IGameSimulation simulation)
        {
            UpdateStarPositions();
            RenderBoundary(simulation.UniverseRadius);
            RenderSunHalo(simulation.Sun);

            HashSet<int> activeIds = new HashSet<int>();
            float playerRadius = simulation.Status == GameStatus.Lost ? 0f : simulation.Player.Radius;

            foreach (IOrbView orb in simulation.Orbs)
            {
                if (orb.Mass <= 0f)
                {
                    continue;
                }

                activeIds.Add(orb.Id);
                if (!_orbVisuals.TryGetValue(orb.Id, out OrbVisual? visual))
                {
                    visual = CreateOrbVisual(orb.Kind);
                    _orbVisuals[orb.Id] = visual;
                    _canvas.Children.Add(visual.Container);
                }

                UpdateOrbVisual(visual, orb, playerRadius);
            }

            List<int> staleIds = new List<int>();
            foreach (KeyValuePair<int, OrbVisual> pair in _orbVisuals)
            {
                if (!activeIds.Contains(pair.Key))
                {
                    _canvas.Children.Remove(pair.Value.Container);
                    staleIds.Add(pair.Key);
                }
            }

            foreach (int id in staleIds)
            {
                _orbVisuals.Remove(id);
            }

            RenderAimIndicator(simulation);
        }

        private OrbVisual CreateOrbVisual(OrbKind kind)
        {
            Canvas design = new Canvas
            {
                Width = 100,
                Height = 100
            };

            Viewbox container = new Viewbox
            {
                Child = design,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            };

            if (kind == OrbKind.Sun)
            {
                Path corona = new Path
                {
                    Data = _sunCoronaGeometry,
                    Fill = _sunCoronaBrush,
                    Stroke = _inkBrush,
                    StrokeThickness = 2.8,
                    StrokeLineJoin = PenLineJoin.Round
                };
                design.Children.Add(corona);

                Ellipse sunBody = new Ellipse
                {
                    Width = 74,
                    Height = 74,
                    Fill = _sunBodyBrush,
                    Stroke = _inkBrush,
                    StrokeThickness = 3.0
                };
                Canvas.SetLeft(sunBody, 13);
                Canvas.SetTop(sunBody, 13);
                design.Children.Add(sunBody);

                // Relaxed squinted eyes (- -) and happy triangle mouth
                design.Children.Add(CreateInkLine(29, 43, 42, 43, 3.6));
                design.Children.Add(CreateInkLine(58, 43, 71, 43, 3.6));
                design.Children.Add(new Path
                {
                    Data = _sunMouthGeometry,
                    Fill = FreezeBrush(new SolidColorBrush(Color.FromRgb(255, 237, 213))),
                    Stroke = _inkBrush,
                    StrokeThickness = 3.0,
                    StrokeLineJoin = PenLineJoin.Round
                });

                return new OrbVisual(container, sunBody);
            }

            Ellipse body = new Ellipse
            {
                Width = 94,
                Height = 94,
                Stroke = _inkBrush,
                StrokeThickness = 3.2
            };
            Canvas.SetLeft(body, 3);
            Canvas.SetTop(body, 3);
            design.Children.Add(body);

            if (kind == OrbKind.Player)
            {
                body.Fill = _playerBrush;

                // Cute vertical eyes (| |) and small v smile
                design.Children.Add(CreateInkLine(35, 36, 35, 46, 4.2));
                design.Children.Add(CreateInkLine(65, 36, 65, 46, 4.2));
                design.Children.Add(new Path
                {
                    Data = _playerSmileGeometry,
                    Stroke = _inkBrush,
                    StrokeThickness = 3.8,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round
                });

                return new OrbVisual(container, body);
            }

            // Enemy has both expressions pre-built so switching Red <-> Purple on growth is instant
            Canvas smallerFace = BuildSmallerEnemyFace();
            Canvas largerFace = BuildLargerEnemyFace();
            design.Children.Add(smallerFace);
            design.Children.Add(largerFace);

            return new OrbVisual(container, body, smallerFace, largerFace);
        }

        private Canvas BuildSmallerEnemyFace()
        {
            Canvas face = new Canvas { Width = 100, Height = 100 };

            // Large wide startled eyes matching the sketch
            Ellipse leftEye = new Ellipse
            {
                Width = 23,
                Height = 23,
                Fill = Brushes.White,
                Stroke = _inkBrush,
                StrokeThickness = 3.2
            };
            Canvas.SetLeft(leftEye, 18);
            Canvas.SetTop(leftEye, 26);
            face.Children.Add(leftEye);

            Ellipse rightEye = new Ellipse
            {
                Width = 23,
                Height = 23,
                Fill = Brushes.White,
                Stroke = _inkBrush,
                StrokeThickness = 3.2
            };
            Canvas.SetLeft(rightEye, 59);
            Canvas.SetTop(rightEye, 26);
            face.Children.Add(rightEye);

            // Pupils
            face.Children.Add(CreateDot(27.0, 35.0, 5.2));
            face.Children.Add(CreateDot(68.0, 35.0, 5.2));

            // Cheek nervous dots (:)
            face.Children.Add(CreateDot(10.5, 42.5, 3.8));
            face.Children.Add(CreateDot(10.0, 51.5, 3.8));
            face.Children.Add(CreateDot(85.5, 42.5, 3.8));
            face.Children.Add(CreateDot(86.0, 51.5, 3.8));

            // Wide wavy trembling mouth
            face.Children.Add(new Path
            {
                Data = _scaredMouthGeometry,
                Stroke = _inkBrush,
                StrokeThickness = 3.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            });

            return face;
        }

        private Canvas BuildLargerEnemyFace()
        {
            Canvas face = new Canvas { Width = 100, Height = 100 };

            // Small intense eyes high above the wide teeth box
            face.Children.Add(CreateInkLine(33, 29, 33, 36, 4.4));
            face.Children.Add(CreateInkLine(67, 29, 67, 36, 4.4));

            // Wide clenched rectangular teeth mouth [ | | ]
            Rectangle mouthBox = new Rectangle
            {
                Width = 48,
                Height = 21,
                RadiusX = 3.5,
                RadiusY = 3.5,
                Fill = FreezeBrush(new SolidColorBrush(Color.FromRgb(255, 250, 244))),
                Stroke = _inkBrush,
                StrokeThickness = 3.4
            };
            Canvas.SetLeft(mouthBox, 26);
            Canvas.SetTop(mouthBox, 49);
            face.Children.Add(mouthBox);

            face.Children.Add(CreateInkLine(42, 49, 42, 70, 3.0));
            face.Children.Add(CreateInkLine(58, 49, 58, 70, 3.0));

            return face;
        }

        private Line CreateInkLine(double x1, double y1, double x2, double y2, double thickness)
        {
            return new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = _inkBrush,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        private Ellipse CreateDot(double left, double top, double size)
        {
            Ellipse dot = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = _inkBrush
            };
            Canvas.SetLeft(dot, left);
            Canvas.SetTop(dot, top);
            return dot;
        }

        private void UpdateOrbVisual(OrbVisual visual, IOrbView orb, float playerRadius)
        {
            Point center = _viewport.WorldToScreen(orb.PositionXY);
            double screenRadius = Math.Max(4.5, _viewport.ScaleLength(orb.Radius));

            // Align inner body circle exactly with physics radius (Sun body r=37/50, Orb body r=47/50)
            double displayRadius = orb.Kind == OrbKind.Sun
                ? screenRadius * (50.0 / 37.0)
                : screenRadius * (50.0 / 47.0);
            double diameter = displayRadius * 2.0;

            visual.Container.Width = diameter;
            visual.Container.Height = diameter;
            Canvas.SetLeft(visual.Container, center.X - displayRadius);
            Canvas.SetTop(visual.Container, center.Y - displayRadius);

            if (orb.Kind == OrbKind.Enemy)
            {
                const float epsilon = 1e-4f;
                bool isSmaller = orb.Radius < playerRadius - epsilon;

                visual.Body.Fill = isSmaller ? _purpleBrush : _redBrush;

                if (visual.SmallerFace != null && visual.LargerFace != null)
                {
                    visual.SmallerFace.Visibility = isSmaller ? Visibility.Visible : Visibility.Collapsed;
                    visual.LargerFace.Visibility = isSmaller ? Visibility.Collapsed : Visibility.Visible;
                }
            }
        }

        private void InitializeBackgroundStars()
        {
            Random rng = new Random(4091);
            for (int i = 0; i < 120; i++)
            {
                double size = i % 10 == 0
                    ? 2.4 + (rng.NextDouble() * 1.1)
                    : 1.1 + (rng.NextDouble() * 1.0);
                byte alpha = (byte)(45 + rng.Next(135));
                Color starColor = i % 6 == 0
                    ? Color.FromArgb(alpha, 186, 220, 255)
                    : (i % 11 == 0
                        ? Color.FromArgb(alpha, 254, 232, 186)
                        : Color.FromArgb(alpha, 236, 242, 255));

                Ellipse star = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = FreezeBrush(new SolidColorBrush(starColor)),
                    IsHitTestVisible = false
                };

                _stars.Add((star, rng.NextDouble(), rng.NextDouble()));
                _canvas.Children.Add(star);
            }
        }

        private void UpdateStarPositions()
        {
            double width = _viewport.ViewportWidth;
            double height = _viewport.ViewportHeight;
            if (width <= 0.0 || height <= 0.0)
            {
                return;
            }

            foreach ((Ellipse star, double normX, double normY) in _stars)
            {
                Canvas.SetLeft(star, normX * width);
                Canvas.SetTop(star, normY * height);
            }
        }

        private void RenderBoundary(float universeRadius)
        {
            Point center = _viewport.WorldToScreen(Vector2.Zero);
            double radiusScreen = Math.Max(1.0, _viewport.ScaleLength(universeRadius));
            double diameter = radiusScreen * 2.0;

            _universeWash.Width = diameter;
            _universeWash.Height = diameter;
            Canvas.SetLeft(_universeWash, center.X - radiusScreen);
            Canvas.SetTop(_universeWash, center.Y - radiusScreen);

            Point blueCenter = _viewport.WorldToScreen(new Vector2(-universeRadius * 0.34f, universeRadius * 0.24f));
            double blueRadius = radiusScreen * 0.62;
            _nebulaBlue.Width = blueRadius * 2.0;
            _nebulaBlue.Height = blueRadius * 2.0;
            Canvas.SetLeft(_nebulaBlue, blueCenter.X - blueRadius);
            Canvas.SetTop(_nebulaBlue, blueCenter.Y - blueRadius);

            Point violetCenter = _viewport.WorldToScreen(new Vector2(universeRadius * 0.36f, -universeRadius * 0.28f));
            double violetRadius = radiusScreen * 0.56;
            _nebulaViolet.Width = violetRadius * 2.0;
            _nebulaViolet.Height = violetRadius * 2.0;
            Canvas.SetLeft(_nebulaViolet, violetCenter.X - violetRadius);
            Canvas.SetTop(_nebulaViolet, violetCenter.Y - violetRadius);

            _boundaryRing.Width = diameter;
            _boundaryRing.Height = diameter;
            Canvas.SetLeft(_boundaryRing, center.X - radiusScreen);
            Canvas.SetTop(_boundaryRing, center.Y - radiusScreen);
        }

        private void RenderSunHalo(IOrbView sun)
        {
            if (sun.Mass <= 0f)
            {
                _sunSoftGlow.Visibility = Visibility.Collapsed;
                return;
            }

            _sunSoftGlow.Visibility = Visibility.Visible;
            Point center = _viewport.WorldToScreen(sun.PositionXY);
            double haloRadius = Math.Max(10.0, _viewport.ScaleLength(sun.Radius) * 2.0);
            double diameter = haloRadius * 2.0;

            _sunSoftGlow.Width = diameter;
            _sunSoftGlow.Height = diameter;
            Canvas.SetLeft(_sunSoftGlow, center.X - haloRadius);
            Canvas.SetTop(_sunSoftGlow, center.Y - haloRadius);
        }

        private void RenderAimIndicator(IGameSimulation simulation)
        {
            if (!_showAimIndicator ||
                simulation.Status != GameStatus.Running ||
                simulation.Player.Mass <= 0f ||
                _aimDirection.LengthSquared() <= 1e-8f)
            {
                _thrustLine.Visibility = Visibility.Collapsed;
                _thrustArrowHead.Visibility = Visibility.Collapsed;
                return;
            }

            Vector2 recoilDir = -Vector2.Normalize(_aimDirection);
            float r = simulation.Player.Radius;
            Point playerScreen = _viewport.WorldToScreen(simulation.Player.PositionXY);
            double screenRadius = Math.Max(4.5, _viewport.ScaleLength(r));

            Vector2 screenDir = Vector2.Normalize(new Vector2(recoilDir.X, -recoilDir.Y));
            Vector2 perpDir = new Vector2(-screenDir.Y, screenDir.X);

            double arrowLength = Math.Max(28.0, screenRadius * 1.45);
            double headLength = 11.0;
            double headHalfWidth = 6.5;

            Vector2 startPt = new Vector2((float)playerScreen.X, (float)playerScreen.Y) + (screenDir * (float)(screenRadius + 5.0));
            Vector2 tipPt = startPt + (screenDir * (float)arrowLength);
            Vector2 shaftEndPt = tipPt - (screenDir * (float)(headLength * 0.75));

            _thrustLine.X1 = startPt.X;
            _thrustLine.Y1 = startPt.Y;
            _thrustLine.X2 = shaftEndPt.X;
            _thrustLine.Y2 = shaftEndPt.Y;
            _thrustLine.Visibility = Visibility.Visible;

            Vector2 leftWing = (tipPt - (screenDir * (float)headLength)) + (perpDir * (float)headHalfWidth);
            Vector2 rightWing = (tipPt - (screenDir * (float)headLength)) - (perpDir * (float)headHalfWidth);

            _thrustArrowHead.Points = new PointCollection
            {
                new Point(tipPt.X, tipPt.Y),
                new Point(leftWing.X, leftWing.Y),
                new Point(rightWing.X, rightWing.Y)
            };
            _thrustArrowHead.Visibility = Visibility.Visible;
        }

        private static Geometry BuildWavyCoronaGeometry(int lobes, double innerRadius, double outerRadius)
        {
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext ctx = geometry.Open())
            {
                double step = (Math.PI * 2.0) / lobes;
                Point start = PointOnCircle(50, 50, innerRadius, 0);
                ctx.BeginFigure(start, isFilled: true, isClosed: true);

                for (int i = 0; i < lobes; i++)
                {
                    double a0 = i * step;
                    double aMid = a0 + (step * 0.5);
                    double a1 = (i + 1) * step;

                    double ctrlRadius = (2.0 * outerRadius) - innerRadius;
                    Point ctrl = PointOnCircle(50, 50, ctrlRadius, aMid);
                    Point end = PointOnCircle(50, 50, innerRadius, a1);
                    ctx.QuadraticBezierTo(ctrl, end, isStroked: true, isSmoothJoin: true);
                }
            }

            geometry.Freeze();
            return geometry;
        }

        private static Point PointOnCircle(double cx, double cy, double radius, double angleRad)
        {
            return new Point(cx + (Math.Cos(angleRad) * radius), cy + (Math.Sin(angleRad) * radius));
        }

        private static RadialGradientBrush CreateUniverseInteriorBrush()
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(85, 24, 42, 88), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(52, 14, 24, 56), 0.72));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(80, 30, 52, 102), 1.0));
            brush.Freeze();
            return brush;
        }

        private static RadialGradientBrush CreateOrbBrush(Color light, Color baseColor)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.36, 0.30),
                RadiusX = 0.62,
                RadiusY = 0.62
            };
            brush.GradientStops.Add(new GradientStop(light, 0.0));
            brush.GradientStops.Add(new GradientStop(baseColor, 1.0));
            brush.Freeze();
            return brush;
        }

        private static RadialGradientBrush CreateSoftHalo(Color inner, Color mid)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            brush.GradientStops.Add(new GradientStop(inner, 0.15));
            brush.GradientStops.Add(new GradientStop(mid, 0.65));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, mid.R, mid.G, mid.B), 1.0));
            brush.Freeze();
            return brush;
        }

        private static Brush FreezeBrush(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }

        private static Geometry FreezeGeometry(Geometry geometry)
        {
            geometry.Freeze();
            return geometry;
        }
    }
}
