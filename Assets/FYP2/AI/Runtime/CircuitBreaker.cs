using System;

namespace FYP2.AI
{
    public enum CircuitState { Closed, Open, HalfOpen }

    /// <summary>
    /// Standard 3-state Software Engineering Circuit Breaker (NFR-09 fault tolerance).
    /// Protects VR frame pacing and user experience from slow or unreachable LLM endpoints.
    /// </summary>
    public sealed class CircuitBreaker
    {
        readonly int failureThreshold;
        readonly double openDurationSeconds;
        readonly Func<double> clock;

        CircuitState state = CircuitState.Closed;
        int consecutiveFailures;
        double openedAt;

        public CircuitState State
        {
            get
            {
                if (state == CircuitState.Open && clock() - openedAt >= openDurationSeconds)
                    state = CircuitState.HalfOpen;
                return state;
            }
        }

        public int ConsecutiveFailures => consecutiveFailures;

        public CircuitBreaker(int failureThreshold = 2, double openDurationSeconds = 30.0, Func<double> clockProvider = null)
        {
            this.failureThreshold = Math.Max(1, failureThreshold);
            this.openDurationSeconds = Math.Max(0.5, openDurationSeconds);
            clock = clockProvider ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0);
        }

        public bool AllowRequest()
        {
            var current = State;
            return current == CircuitState.Closed || current == CircuitState.HalfOpen;
        }

        public void RecordSuccess()
        {
            consecutiveFailures = 0;
            state = CircuitState.Closed;
        }

        public void RecordFailure()
        {
            consecutiveFailures++;
            if (state == CircuitState.HalfOpen || consecutiveFailures >= failureThreshold)
            {
                state = CircuitState.Open;
                openedAt = clock();
            }
        }

        public void Reset()
        {
            consecutiveFailures = 0;
            state = CircuitState.Closed;
            openedAt = 0;
        }
    }
}
