using System.Diagnostics;
using System.Numerics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Osmos.App
{
    public partial class MainWindow : Window
    {
        private readonly IGameSimulation _simulation;
        private readonly Viewport _viewport;
        private readonly GameLoopHost _loop;
        private readonly GameCanvasRenderer _renderer;
        private readonly InputAdapter _input;
        private readonly Stopwatch _frameTimer = new Stopwatch();
        private TimeSpan _lastFrameTime;
        private bool _hasFittedInitialViewport;
        private bool _isCursorInsideCanvas;
        private bool _isRightPanning;
        private Point _lastPanPoint;

        public MainWindow()
        {
            InitializeComponent();

            GameConfig demoConfig = GameConfig.Default with
            {
                UniverseRadius = 700f,
                WinRadius = 38f,
                Density = 1f,
                GravitationalConstant = 450f,
                SunMass = 12_000f,
                MinGravityDistance = 20f,
                PlayerInitialMass = 1_400f,
                PlayerInitialOrbitRadius = 260f,
                EnemyCount = 22,
                EnemyMassMin = 500f,
                EnemyMassMax = 3_600f,
                EnemyOrbitRadiusMin = 140f,
                EnemyOrbitRadiusMax = 580f,
                SplitFraction = 0.035f,
                SplitMinPlayerMass = 220f,
                SplitEjectionSpeed = 165f,
                SplitCooldownSeconds = 0.12f,
                FixedDeltaSeconds = 0.01f,
                RngSeed = 3080
            };

            _simulation = new GameWorld(demoConfig);
            _viewport = new Viewport();
            _loop = new GameLoopHost(_simulation);
            _renderer = new GameCanvasRenderer(_viewport, WorldCanvas);
            _input = new InputAdapter(_simulation, _viewport);

            _simulation.GameEnded += OnGameEnded;

            _frameTimer.Start();
            _lastFrameTime = _frameTimer.Elapsed;
            CompositionTarget.Rendering += OnCompositionTargetRendering;
            Closed += (_, _) => CompositionTarget.Rendering -= OnCompositionTargetRendering;

            UpdateHud();
            ShowOverlay(
                "Force Reception",
                "Click or hold left mouse button to propel in the opposite direction.\nScroll to zoom · Right-drag to pan · Space to pause",
                "Begin",
                showLegend: true,
                Color.FromArgb(120, 148, 196, 255));
        }

        public void Restart()
        {
            _input.OnMouseLeftButtonUp();
            _isRightPanning = false;
            _simulation.Reset();
            _loop.Start();
            OverlayBorder.Visibility = Visibility.Collapsed;
            PauseButton.Content = "Pause";
            UpdateHud();
        }

        private void OnCompositionTargetRendering(object? sender, EventArgs e)
        {
            TimeSpan now = _frameTimer.Elapsed;
            float elapsedSeconds = (float)(now - _lastFrameTime).TotalSeconds;
            _lastFrameTime = now;

            _viewport.StepSmoothZoom(elapsedSeconds);

            if (_loop.IsRunning && !_loop.IsPaused && _simulation.Status == GameStatus.Running)
            {
                _input.TickHoldFire();
                _loop.Tick(elapsedSeconds);
            }

            bool showAim = _isCursorInsideCanvas && !_isRightPanning && _loop.IsRunning && !_loop.IsPaused;
            _renderer.SetAimIndicator(_input.CurrentAimDirection, showAim);
            _renderer.Render(_simulation);
            UpdateHud();
        }

        private void OnGameEnded(object? sender, GameEndedEventArgs e)
        {
            _input.OnMouseLeftButtonUp();
            _isRightPanning = false;
            if (WorldCanvas.IsMouseCaptured)
            {
                WorldCanvas.ReleaseMouseCapture();
            }

            _loop.Stop();

            if (e.Status == GameStatus.Won)
            {
                ShowOverlay(
                    "Stage Complete",
                    $"Reached radius {_simulation.Player.Radius:0.0} (target {_simulation.WinRadius:0.0}).",
                    "Play Again",
                    showLegend: false,
                    Color.FromArgb(160, 110, 231, 183));
            }
            else
            {
                ShowOverlay(
                    "Absorbed",
                    "Your orb was lost to a larger body or the outer boundary.",
                    "Try Again",
                    showLegend: false,
                    Color.FromArgb(160, 248, 113, 113));
            }
        }

        private void UpdateHud()
        {
            float currentRadius = _simulation.Status == GameStatus.Lost ? 0f : _simulation.Player.Radius;
            float winRadius = _simulation.WinRadius;
            double progress = winRadius > 0f ? Math.Clamp(currentRadius / winRadius, 0f, 1f) : 0.0;

            PlayerSizeText.Text = $"{currentRadius:0.0} / {winRadius:0.0}";
            WinProgressBar.Value = progress;
            ZoomText.Text = $"{_viewport.Zoom:0.00}x";

            int purpleCount = 0;
            int redCount = 0;
            foreach (IOrbView orb in _simulation.Orbs)
            {
                if (orb.Kind != OrbKind.Enemy)
                {
                    continue;
                }

                if (orb.Radius < currentRadius - 1e-4f)
                {
                    purpleCount++;
                }
                else
                {
                    redCount++;
                }
            }

            TargetStatsText.Text = $"{purpleCount} smaller · {redCount} larger";
        }

        private void ShowOverlay(string title, string subtitle, string buttonText, bool showLegend, Color dividerColor)
        {
            OverlayTitleText.Text = title;
            OverlaySubtitleText.Text = subtitle;
            PrimaryActionButton.Content = buttonText;
            OverlayLegendPanel.Visibility = showLegend ? Visibility.Visible : Visibility.Collapsed;
            OverlayDivider.Fill = new SolidColorBrush(dividerColor);
            OverlayBorder.Visibility = Visibility.Visible;
        }

        private void WorldCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            _viewport.ViewportWidth = (float)e.NewSize.Width;
            _viewport.ViewportHeight = (float)e.NewSize.Height;

            if (!_hasFittedInitialViewport && e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                _viewport.FitUniverse(_simulation.UniverseRadius);
                _hasFittedInitialViewport = true;
            }

            _renderer.Render(_simulation);
            UpdateHud();
        }

        private void WorldCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            Point currentPos = e.GetPosition(WorldCanvas);
            _isCursorInsideCanvas = true;

            if (_isRightPanning)
            {
                Vector2 delta = new Vector2(
                    (float)(currentPos.X - _lastPanPoint.X),
                    (float)(currentPos.Y - _lastPanPoint.Y));
                _viewport.PanByScreenDelta(delta);
                _lastPanPoint = currentPos;
                return;
            }

            _input.OnMouseMove(currentPos);
        }

        private void WorldCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!_loop.IsRunning || _loop.IsPaused)
            {
                return;
            }

            WorldCanvas.CaptureMouse();
            _input.OnMouseLeftButtonDown(e.GetPosition(WorldCanvas));
        }

        private void WorldCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (WorldCanvas.IsMouseCaptured && !_isRightPanning)
            {
                WorldCanvas.ReleaseMouseCapture();
            }

            _input.OnMouseLeftButtonUp();
        }

        private void WorldCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isRightPanning = true;
            _lastPanPoint = e.GetPosition(WorldCanvas);
            WorldCanvas.CaptureMouse();
        }

        private void WorldCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isRightPanning = false;
            if (WorldCanvas.IsMouseCaptured && !_input.IsLeftMouseHeld)
            {
                WorldCanvas.ReleaseMouseCapture();
            }
        }

        private void WorldCanvas_MouseLeave(object sender, MouseEventArgs e)
        {
            _isCursorInsideCanvas = false;
        }

        private void WorldCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            _input.OnMouseWheel(e.Delta);
            UpdateHud();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space || e.Key == Key.P)
            {
                TogglePause();
                return;
            }

            if (e.Key == Key.R)
            {
                Restart();
                return;
            }

            if (e.Key == Key.F)
            {
                _viewport.FitUniverse(_simulation.UniverseRadius);
                UpdateHud();
            }
        }

        private void TogglePause()
        {
            if (!_loop.IsRunning || _simulation.Status != GameStatus.Running)
            {
                return;
            }

            _input.OnMouseLeftButtonUp();
            _loop.TogglePause();

            if (_loop.IsPaused)
            {
                PauseButton.Content = "Resume";
                ShowOverlay(
                    "Paused",
                    "Press Space or click Resume to continue.",
                    "Resume",
                    showLegend: true,
                    Color.FromArgb(140, 226, 232, 240));
            }
            else
            {
                PauseButton.Content = "Pause";
                OverlayBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            TogglePause();
        }

        private void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            Restart();
        }

        private void FitButton_Click(object sender, RoutedEventArgs e)
        {
            _viewport.FitUniverse(_simulation.UniverseRadius);
            UpdateHud();
        }

        private void PrimaryActionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_loop.IsPaused)
            {
                TogglePause();
                return;
            }

            if (_simulation.Status != GameStatus.Running)
            {
                Restart();
                return;
            }

            _loop.Start();
            OverlayBorder.Visibility = Visibility.Collapsed;
            PauseButton.Content = "Pause";
        }
    }
}
