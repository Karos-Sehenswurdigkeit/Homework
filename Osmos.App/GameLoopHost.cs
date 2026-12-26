using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Osmos.App
{
    public class GameLoopHost
    {
        private readonly IGameSimulation _simulation;
        private float _accumulator;

        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }

        public GameLoopHost(IGameSimulation simulation)
        {
            _simulation = simulation;
        }

        public void Start()
        {
            IsRunning = true;
            IsPaused = false;
            _accumulator = 0f;
        }

        public void Stop()
        {
            IsRunning = false;
            IsPaused = false;
            _accumulator = 0f;
        }

        public void TogglePause()
        {
            if (!IsRunning || _simulation.Status != GameStatus.Running)
            {
                return;
            }

            IsPaused = !IsPaused;
            _accumulator = 0f;
        }

        public void Tick(float elapsedSeconds)
        {
            if (!IsRunning || IsPaused || _simulation.Status != GameStatus.Running)
            {
                return;
            }

            if (elapsedSeconds <= 0f)
            {
                return;
            }

            float fixedDt = _simulation.Config.FixedDeltaSeconds;
            if (fixedDt <= 0f)
            {
                return;
            }

            _accumulator += MathF.Min(elapsedSeconds, 0.05f);
            while (_accumulator >= fixedDt)
            {
                _simulation.Step(fixedDt);
                _accumulator -= fixedDt;

                if (_simulation.Status != GameStatus.Running)
                {
                    _accumulator = 0f;
                    break;
                }
            }
        }
    }
}
