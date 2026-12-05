namespace ShakaLaka.Quality
{
    /// <summary>
    /// How often the child may ask the drawing helper to try again for the same drawing. The
    /// automatic retry in the recognition client already covers one lost packet; this budget is
    /// for the "Try again" button, so a child tapping it cannot hammer a home server. The budget
    /// resets when a new drawing is made.
    /// </summary>
    public sealed class RetryBudget
    {
        public const int MaxRetries = 3;
        public const float CooldownSeconds = 8f;

        private int _used;
        private float _lastAttempt;

        public int Used
        {
            get { return _used; }
        }

        public int Remaining
        {
            get { return MaxRetries - _used; }
        }

        /// <summary>True when there is no retry in flight and the cooldown has passed.</summary>
        public bool IsReady(float now)
        {
            if (_used >= MaxRetries)
            {
                return false;
            }

            return _used == 0 || now - _lastAttempt >= CooldownSeconds;
        }

        /// <summary>Takes one retry. Returns false when the budget or the cooldown says no.</summary>
        public bool TryConsume(float now)
        {
            if (!IsReady(now))
            {
                return false;
            }

            _used++;
            _lastAttempt = now;
            return true;
        }

        public void Reset()
        {
            _used = 0;
            _lastAttempt = 0f;
        }

        /// <summary>What to tell a child who has to wait, or null when a retry is available.</summary>
        public string WaitMessage
        {
            get
            {
                if (_used >= MaxRetries)
                {
                    return "Let's make a new drawing and try again.";
                }

                return "Let's wait a moment, then try again.";
            }
        }
    }
}
