using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

public enum TimerState { Idle, Running, Paused }

/// <summary>
/// A pause-aware stopwatch. Pure state only — the UI polls <see cref="Elapsed"/>
/// on a timer to render ticks. Time spent paused is recorded as break minutes so
/// the saved session's net duration equals the actively-worked time.
/// </summary>
public sealed class TimerService
{
    private DateTime _sessionStart;
    private DateTime _segmentStart;
    private TimeSpan _accumulated;

    public event EventHandler? StateChanged;

    public TimerState State { get; private set; } = TimerState.Idle;

    public bool IsRunning => State == TimerState.Running;
    public bool IsPaused => State == TimerState.Paused;
    public bool IsActive => State != TimerState.Idle;

    public DateTime StartedAt => _sessionStart;

    /// <summary>Actively-worked elapsed time, excluding paused spans.</summary>
    public TimeSpan Elapsed =>
        State == TimerState.Running ? _accumulated + (DateTime.Now - _segmentStart) : _accumulated;

    public void Start()
    {
        if (State != TimerState.Idle) return;
        _sessionStart = DateTime.Now;
        _segmentStart = _sessionStart;
        _accumulated = TimeSpan.Zero;
        State = TimerState.Running;
        OnChanged();
    }

    public void Pause()
    {
        if (State != TimerState.Running) return;
        _accumulated += DateTime.Now - _segmentStart;
        State = TimerState.Paused;
        OnChanged();
    }

    public void Resume()
    {
        if (State != TimerState.Paused) return;
        _segmentStart = DateTime.Now;
        State = TimerState.Running;
        OnChanged();
    }

    public void Toggle()
    {
        switch (State)
        {
            case TimerState.Idle: Start(); break;
            case TimerState.Running: Pause(); break;
            case TimerState.Paused: Resume(); break;
        }
    }

    /// <summary>
    /// Finalizes the timer and returns the session to persist (with the given notes).
    /// Returns null if nothing meaningful was tracked. Resets to Idle afterward.
    /// </summary>
    public WorkSession? Stop(string? notes = null)
    {
        if (State == TimerState.Idle) return null;

        if (State == TimerState.Running)
            _accumulated += DateTime.Now - _segmentStart;

        var end = DateTime.Now;
        var worked = _accumulated;
        var start = _sessionStart;

        Reset();

        if (worked < TimeSpan.FromSeconds(1)) return null;

        var gross = end - start;
        var breakMinutes = (int)Math.Max(0, Math.Round((gross - worked).TotalMinutes));

        return new WorkSession
        {
            Start = start,
            End = end,
            BreakMinutes = breakMinutes,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        };
    }

    public void Reset()
    {
        State = TimerState.Idle;
        _accumulated = TimeSpan.Zero;
        OnChanged();
    }

    private void OnChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
