using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using Game.Core.Game;
using Game.Core.Models;

namespace Game.WPF
{
    public class GameViewModel : INotifyPropertyChanged
    {
        private readonly GameWorld _world;
        private IGameState _currentState = null!;
        private string _statusText = "Ready";
        private string _playerSizeText = "22.0 / 56.0";
        private string _zoomText = "Zoom: 0.42x";
        private double _progressRatio;
        private bool _isOverlayVisible = true;
        private string _overlayTitle = "Force Reception";
        private string _overlaySubtitle = "Left-click to eject matter & propel. Roll wheel to zoom. Absorb purple orbs, avoid red orbs and the boundary.";
        private string _primaryActionText = "Start Game";

        public Camera2D Camera { get; }
        public GameWorld World => _world;
        public IGameState CurrentState => _currentState;
        public string StatusText
        {
            get => _statusText;
            private set => SetField(ref _statusText, value);
        }
        public string PlayerSizeText
        {
            get => _playerSizeText;
            private set => SetField(ref _playerSizeText, value);
        }
        public string ZoomText
        {
            get => _zoomText;
            private set => SetField(ref _zoomText, value);
        }
        public double ProgressRatio
        {
            get => _progressRatio;
            private set => SetField(ref _progressRatio, value);
        }
        public bool IsOverlayVisible
        {
            get => _isOverlayVisible;
            private set => SetField(ref _isOverlayVisible, value);
        }
        public string OverlayTitle
        {
            get => _overlayTitle;
            private set => SetField(ref _overlayTitle, value);
        }
        public string OverlaySubtitle
        {
            get => _overlaySubtitle;
            private set => SetField(ref _overlaySubtitle, value);
        }
        public string PrimaryActionText
        {
            get => _primaryActionText;
            private set => SetField(ref _primaryActionText, value);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public GameViewModel(GameWorld? world = null, Camera2D? camera = null)
        {
            _world = world ?? new GameWorld();
            Camera = camera ?? new Camera2D();
            _world.GameEnded += OnGameEnded;

            SetReadyState();
            RefreshHud();
        }

        public void OnFrameTick(double dt)
        {
            _currentState.Update(dt);
            RefreshHud();
        }

        public void OnMouseWheel(int delta)
        {
            Camera.ZoomBy(delta);
            ZoomText = $"Zoom: {Camera.Zoom:0.00}x";
        }

        public void OnLeftClick(Point screenPos)
        {
            Vector2D worldPos = Camera.ScreenToWorld(screenPos);
            _currentState.HandlePrimaryClick(worldPos);
            RefreshHud();
        }

        public void OnTogglePause()
        {
            _currentState.HandleTogglePause();
            RefreshHud();
        }

        public void OnPrimaryAction()
        {
            if (_currentState.Status == GamePlayStatus.Ready)
            {
                StartPlaying();
                return;
            }

            if (_currentState.Status == GamePlayStatus.Paused)
            {
                StartPlaying();
                return;
            }

            RestartGame();
        }

        public void RestartGame()
        {
            _world.Reset();
            StartPlaying();
            RefreshHud();
        }

        private void StartPlaying()
        {
            _currentState = new PlayingState(_world, PauseGame);
            IsOverlayVisible = false;
            StatusText = "Playing";
        }

        private void PauseGame()
        {
            _currentState = new PausedState(StartPlaying);
            IsOverlayVisible = true;
            OverlayTitle = "Paused";
            OverlaySubtitle = "Press Space / P or click Resume to continue.";
            PrimaryActionText = "Resume";
            StatusText = "Paused";
        }

        private void SetReadyState()
        {
            _currentState = new ReadyState(StartPlaying);
            IsOverlayVisible = true;
            OverlayTitle = "Force Reception";
            OverlaySubtitle = "Left-click to fire & propel. Mouse wheel to zoom. Absorb purple orbs; avoid red orbs & boundary.";
            PrimaryActionText = "Start Game";
            StatusText = "Ready";
        }

        private void OnGameEnded(GameResult result)
        {
            _currentState = new EndedState(result);
            IsOverlayVisible = true;

            if (result == GameResult.Victory)
            {
                OverlayTitle = "Victory!";
                OverlaySubtitle = "You grew larger than the stage threshold.";
                StatusText = "Victory";
            }
            else
            {
                OverlayTitle = "Defeated";
                OverlaySubtitle = "Your orb was absorbed.";
                StatusText = "Defeated";
            }

            PrimaryActionText = "Play Again";
            RefreshHud();
        }

        private void RefreshHud()
        {
            double currentRadius = _world.Player.IsAlive ? _world.Player.Radius : 0.0;
            double threshold = _world.WinRadiusThreshold;
            PlayerSizeText = $"Size: {currentRadius:0.0} / {threshold:0.0}";
            ProgressRatio = threshold > 0.0 ? Math.Clamp(currentRadius / threshold, 0.0, 1.0) : 0.0;
            ZoomText = $"Zoom: {Camera.Zoom:0.00}x";
        }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
