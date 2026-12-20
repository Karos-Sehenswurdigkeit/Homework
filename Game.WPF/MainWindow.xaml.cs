using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Game.WPF
{
    public partial class MainWindow : Window
    {
        private readonly GameViewModel _viewModel;
        private readonly OrbRenderer _renderer;
        private readonly Stopwatch _frameTimer = new Stopwatch();
        private TimeSpan _lastFrameTime;
        private bool _hasFittedInitialViewport;

        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new GameViewModel();
            _renderer = new OrbRenderer(WorldCanvas);
            DataContext = _viewModel;

            _frameTimer.Start();
            _lastFrameTime = _frameTimer.Elapsed;
            CompositionTarget.Rendering += OnCompositionTargetRendering;
            Closed += (_, _) => CompositionTarget.Rendering -= OnCompositionTargetRendering;
        }

        private void OnCompositionTargetRendering(object? sender, EventArgs e)
        {
            TimeSpan now = _frameTimer.Elapsed;
            double dt = (now - _lastFrameTime).TotalSeconds;
            _lastFrameTime = now;

            if (dt > 0.0)
            {
                _viewModel.OnFrameTick(dt);
            }

            _renderer.Render(_viewModel.World, _viewModel.Camera);
        }

        private void WorldCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            _viewModel.Camera.ViewportWidth = e.NewSize.Width;
            _viewModel.Camera.ViewportHeight = e.NewSize.Height;

            if (!_hasFittedInitialViewport && e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                _viewModel.Camera.FitUniverse(_viewModel.World.UniverseRadius);
                _hasFittedInitialViewport = true;
            }

            _renderer.Render(_viewModel.World, _viewModel.Camera);
        }

        private void WorldCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point screenPos = e.GetPosition(WorldCanvas);
            _viewModel.OnLeftClick(screenPos);
        }

        private void WorldCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            _viewModel.OnMouseWheel(e.Delta);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space || e.Key == Key.P)
            {
                _viewModel.OnTogglePause();
                return;
            }

            if (e.Key == Key.R)
            {
                _viewModel.RestartGame();
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.OnTogglePause();
        }

        private void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.RestartGame();
        }

        private void PrimaryActionButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.OnPrimaryAction();
        }
    }
}
