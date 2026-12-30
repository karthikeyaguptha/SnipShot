namespace SnipShot.Core.Thumbnails;

/// <summary>Auto-dismiss timer that can be paused (hover, drag).</summary>
public sealed class DismissCountdown
{
    private readonly TimeSpan _minimumAfterPause;

    public DismissCountdown(TimeSpan duration)
    {
        Remaining = duration;
        // After the mouse leaves, give the user a moment even if time was nearly up.
        var two = TimeSpan.FromSeconds(2);
        _minimumAfterPause = duration < two ? duration : two;
    }

    public TimeSpan Remaining { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsExpired => Remaining <= TimeSpan.Zero;

    public void SetPaused(bool paused)
    {
        if (IsPaused && !paused && Remaining < _minimumAfterPause) Remaining = _minimumAfterPause;
        IsPaused = paused;
    }

    /// <summary>Returns true once the countdown has expired.</summary>
    public bool Advance(TimeSpan elapsed)
    {
        if (!IsPaused && elapsed > TimeSpan.Zero) Remaining -= elapsed;
        return IsExpired;
    }
}
