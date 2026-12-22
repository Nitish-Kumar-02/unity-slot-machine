namespace SlotMachine.Core
{
    /// <summary>
    /// Autoplay / turbo state machine. Kept free of Unity types so the
    /// counting rules are unit-testable; the controller only schedules the
    /// next spin when <see cref="ConsumeAutoplay"/> says to.
    /// </summary>
    public class SpinMode
    {
        public int AutoplayRemaining { get; private set; }
        public bool Turbo { get; set; }
        public bool AutoplayActive => AutoplayRemaining > 0;

        public void StartAutoplay(int count) => AutoplayRemaining = count < 0 ? 0 : count;
        public void StopAutoplay() => AutoplayRemaining = 0;

        /// <summary>Call after a spin settles. True = run another autoplay spin.</summary>
        public bool ConsumeAutoplay()
        {
            if (AutoplayRemaining <= 0) return false;
            AutoplayRemaining--;
            return AutoplayRemaining > 0;
        }

        /// <summary>Turbo shortens presentation only; outcomes are unchanged.</summary>
        public float Duration(float baseSeconds) => Turbo ? baseSeconds * 0.45f : baseSeconds;
    }
}
