using UnityEngine;

namespace LOGIYGames.Timers
{
    public sealed class CountdownTimer
    {
        private readonly float duration;
        private float endTime;
        private bool started;

        public bool IsRunning => started && !IsFinished;
        public bool IsFinished => started && Time.time >= endTime;

        public float CurrentTime
        {
            get
            {
                return started ? Mathf.Max(0f, endTime - Time.time) : duration;
            }
        }

        public float Progress
        {
            get
            {
                if (!started)
                    return 0f;

                return duration <= 0f
                    ? 1f
                    : Mathf.Clamp01(1f - CurrentTime / duration);
            }
        }

        public CountdownTimer(float duration)
        {
            this.duration = Mathf.Max(0f, duration);
        }

        public void Start()
        {
            endTime = Time.time + duration;
            started = true;
        }

        public void Stop()
        {
            started = false;
        }
    }
}
