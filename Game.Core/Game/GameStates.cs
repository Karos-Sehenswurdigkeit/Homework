using Game.Core.Models;

namespace Game.Core.Game
{
    public interface IGameState
    {
        GamePlayStatus Status { get; }

        void Update(double dt);

        void HandlePrimaryClick(Vector2D worldPos);

        void HandleTogglePause();
    }

    public class ReadyState : IGameState
    {
        private readonly Action _onStart;

        public GamePlayStatus Status => GamePlayStatus.Ready;

        public ReadyState(Action onStart)
        {
            _onStart = onStart;
        }

        public void Update(double dt)
        {
        }

        public void HandlePrimaryClick(Vector2D worldPos)
        {
            _onStart();
        }

        public void HandleTogglePause()
        {
            _onStart();
        }
    }

    public class PlayingState : IGameState
    {
        private readonly GameWorld _world;
        private readonly Action _onPause;

        public GamePlayStatus Status => GamePlayStatus.Playing;

        public PlayingState(GameWorld world, Action onPause)
        {
            _world = world;
            _onPause = onPause;
        }

        public void Update(double dt)
        {
            _world.Update(dt);
        }

        public void HandlePrimaryClick(Vector2D worldPos)
        {
            _world.FirePlayerMatter(worldPos);
        }

        public void HandleTogglePause()
        {
            _onPause();
        }
    }

    public class PausedState : IGameState
    {
        private readonly Action _onResume;

        public GamePlayStatus Status => GamePlayStatus.Paused;

        public PausedState(Action onResume)
        {
            _onResume = onResume;
        }

        public void Update(double dt)
        {
        }

        public void HandlePrimaryClick(Vector2D worldPos)
        {
        }

        public void HandleTogglePause()
        {
            _onResume();
        }
    }

    public class EndedState : IGameState
    {
        public GamePlayStatus Status { get; }

        public EndedState(GameResult result)
        {
            Status = result == GameResult.Victory
                ? GamePlayStatus.Victory
                : GamePlayStatus.Defeat;
        }

        public void Update(double dt)
        {
        }

        public void HandlePrimaryClick(Vector2D worldPos)
        {
        }

        public void HandleTogglePause()
        {
        }
    }
}
